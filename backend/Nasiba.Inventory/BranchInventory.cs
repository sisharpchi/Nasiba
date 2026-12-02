namespace Nasiba.Inventory;

public readonly record struct BatchKey(string Barcode, DateOnly ExpiryDate);

public sealed record BatchAvailability(int Total, int Available, int Reserved, decimal UnitPrice);

public sealed record BagAvailability(int Available, decimal UnitPrice);

public sealed partial class BranchInventory
{
    private readonly BranchProfile branch;
    private readonly TimeProvider clock;
    private readonly HashSet<Guid> staff;
    private readonly Lock inventoryLock = new();
    private readonly Dictionary<DateOnly, (TimeOnly Opens, TimeOnly Closes)> openingHours = new();
    private readonly Dictionary<DateOnly, PickupWindow> pickupWindows = new();
    private readonly Dictionary<BatchKey, PublishedBatch> batches = new();
    private readonly Dictionary<string, CatalogProduct> catalog = new(StringComparer.Ordinal);
    private readonly Dictionary<Guid, PublishedBag> bags = new();
    private readonly Dictionary<(BatchKey Batch, Guid Bag), int> transferredUnits = new();
    private readonly List<OfferChange> offerChanges = new();

    public BranchInventory(BranchProfile branch, IEnumerable<Guid> assignedStaff, TimeProvider? clock = null)
    {
        ArgumentOutOfRangeException.ThrowIfEqual(branch.Id, Guid.Empty);
        ArgumentException.ThrowIfNullOrWhiteSpace(branch.Name);
        ArgumentException.ThrowIfNullOrWhiteSpace(branch.Address);
        ArgumentNullException.ThrowIfNull(branch.TimeZone);
        this.branch = branch;
        this.clock = clock ?? TimeProvider.System;
        staff = [.. assignedStaff];
    }

    internal static BranchInventory Restore(BranchSnapshot state, TimeProvider clock)
    {
        var branch = new BranchProfile(state.BranchId, state.Name, state.Address,
            TimeZoneInfo.FindSystemTimeZoneById(state.TimeZoneId))
        {
            Latitude = state.Latitude,
            Longitude = state.Longitude
        };
        var inventory = new BranchInventory(branch, state.Staff, clock);

        foreach (var hours in state.OpeningHours)
        {
            inventory.openingHours.Add(hours.Date, (hours.Opens, hours.Closes));
        }

        foreach (var window in state.Windows)
        {
            inventory.pickupWindows.Add(window.Date, window);
        }

        foreach (var batch in state.Batches)
        {
            inventory.batches.Add(batch.Key, batch.Offer);
        }

        foreach (var product in state.Catalog)
        {
            inventory.catalog.Add(product.Barcode, product);
        }

        foreach (var bag in state.Bags)
        {
            inventory.bags.Add(bag.Id, bag.Offer);
        }

        foreach (var transfer in state.Transfers)
        {
            inventory.transferredUnits.Add((transfer.Batch, transfer.BagId), transfer.Quantity);
        }

        inventory.offerChanges.AddRange(state.Changes);
        return inventory;
    }

    internal BranchSnapshot Capture()
    {
        lock (inventoryLock)
        {
            return new BranchSnapshot(branch.Id, branch.Name, branch.Address, branch.TimeZone.Id,
                branch.Latitude, branch.Longitude, [.. staff],
                openingHours.Select(entry => new DatedOpeningHours(entry.Key, entry.Value.Opens, entry.Value.Closes)).ToArray(),
                [.. pickupWindows.Values],
                batches.Select(entry => new BatchState(entry.Key, entry.Value)).ToArray(),
                bags.Select(entry => new BagState(entry.Key, entry.Value)).ToArray(),
                transferredUnits.Select(entry => new StockTransfer(entry.Key.Batch, entry.Key.Bag, entry.Value)).ToArray(),
                [.. offerChanges])
            {
                Catalog = [.. catalog.Values]
            };
        }
    }

    internal CatalogProduct? FindProduct(Guid staffId, string barcode)
    {
        RequireAssignedStaff(staffId);
        ValidateBarcode(barcode);
        lock (inventoryLock)
        {
            return catalog.GetValueOrDefault(barcode);
        }
    }

    internal bool RegisterProduct(Guid staffId, CatalogProduct product)
    {
        RequireAssignedStaff(staffId);
        ValidateBarcode(product.Barcode);
        ArgumentException.ThrowIfNullOrWhiteSpace(product.Name);
        ArgumentException.ThrowIfNullOrWhiteSpace(product.Category);
        ArgumentException.ThrowIfNullOrWhiteSpace(product.Size);
        lock (inventoryLock)
        {
            if (catalog.TryAdd(product.Barcode, product))
            {
                return true;
            }

            if (catalog[product.Barcode] != product)
            {
                throw new InvalidOperationException("The barcode is already registered for this branch.");
            }

            return false;
        }
    }

    private static void ValidateBarcode(string barcode)
    {
        if (barcode.Length is < 1 or > 32 || barcode.Any(character => !char.IsAsciiDigit(character)))
        {
            throw new ArgumentException("Supply a barcode with 1 to 32 ASCII digits.", nameof(barcode));
        }
    }

    internal void ReplaceStaff(IReadOnlyCollection<Guid> assignedStaff)
    {
        lock (inventoryLock)
        {
            staff.Clear();
            staff.UnionWith(assignedStaff);
        }
    }

    public void SetOpeningHours(Guid staffId, DateOnly date, TimeOnly opens, TimeOnly closes)
    {
        RequireAssignedStaff(staffId);
        ArgumentOutOfRangeException.ThrowIfEqual(date, default);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(opens, closes);
        lock (inventoryLock)
        {
            if (pickupWindows.TryGetValue(date, out var window) && (window.Start < opens || window.End > closes))
            {
                throw new ArgumentException("Opening hours must contain the published pickup window.");
            }

            openingHours[date] = (opens, closes);
        }
    }

    public void PublishPickupWindow(Guid staffId, PickupWindow window)
    {
        RequireAssignedStaff(staffId);
        lock (inventoryLock)
        {
            if (window.Start >= window.End ||
                !openingHours.TryGetValue(window.Date, out var hours) ||
                window.Start < hours.Opens || window.End > hours.Closes)
            {
                throw new ArgumentException("Pickup must have a start and end on the same date within branch hours.", nameof(window));
            }

            pickupWindows[window.Date] = window;
        }
    }

    public void PublishBatch(Guid staffId, BatchKey batch, OfferDetails details, int total, int allocated, decimal unitPrice)
    {
        RequireAssignedStaff(staffId);
        ArgumentException.ThrowIfNullOrWhiteSpace(batch.Barcode);
        ArgumentOutOfRangeException.ThrowIfEqual(batch.ExpiryDate, default);
        ValidateStock(allocated, unitPrice);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(allocated, total);
        lock (inventoryLock)
        {
            RequireEligibleOffer(details, batch.ExpiryDate);
            var publication = new PublishedBatch(details, new BatchAvailability(total, allocated, 0, unitPrice));
            if (!batches.TryAdd(batch, publication))
            {
                throw new InvalidOperationException("The batch is already published.");
            }

            RecordBatchChange(staffId, batch, publication);
        }
    }

    public void EditBatch(Guid staffId, BatchKey batch, OfferDetails details, int total, int allocated, decimal unitPrice)
    {
        RequireAssignedStaff(staffId);
        ValidateStock(allocated, unitPrice);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(allocated, total);
        lock (inventoryLock)
        {
            var previous = batches[batch];
            ArgumentOutOfRangeException.ThrowIfLessThan(allocated, previous.Stock.Reserved);
            var transferred = transferredUnits.Where(entry => entry.Key.Batch == batch).Sum(entry => entry.Value);
            if (transferred > total - allocated)
            {
                throw new ArgumentOutOfRangeException(nameof(total), "Total stock must cover both allocations.");
            }

            RequireEligibleOffer(details, batch.ExpiryDate);
            var publication = previous with
            {
                Details = details,
                Stock = new BatchAvailability(total, allocated - previous.Stock.Reserved, previous.Stock.Reserved, unitPrice)
            };
            batches[batch] = publication;
            RecordBatchChange(staffId, batch, publication);
        }
    }

    public Guid PublishBags(Guid staffId, OfferDetails details, int prepared, decimal unitPrice)
    {
        RequireAssignedStaff(staffId);
        ValidateStock(prepared, unitPrice);
        var bagId = Guid.NewGuid();
        lock (inventoryLock)
        {
            RequireEligibleOffer(details);
            var publication = new PublishedBag(details, new BagAvailability(prepared, unitPrice));
            bags.Add(bagId, publication);
            RecordBagChange(staffId, bagId, publication);
        }

        return bagId;
    }

    public void EditBag(Guid staffId, Guid bagId, OfferDetails details, int prepared, decimal unitPrice)
    {
        RequireAssignedStaff(staffId);
        ValidateStock(prepared, unitPrice);
        lock (inventoryLock)
        {
            var previous = bags[bagId];
            ArgumentOutOfRangeException.ThrowIfLessThan(prepared, previous.Reserved);
            RequireEligibleOffer(details, ingredientCutoff: EarliestTransferredCutoff(bagId));
            var publication = previous with { Details = details, Stock = new BagAvailability(prepared - previous.Reserved, unitPrice) };
            bags[bagId] = publication;
            RecordBagChange(staffId, bagId, publication);
        }
    }

    public void PauseBatch(Guid staffId, BatchKey batch)
    {
        RequireAssignedStaff(staffId);
        lock (inventoryLock)
        {
            PauseBatchCore(staffId, batch);
        }
    }

    private void PauseBatchCore(Guid actor, BatchKey batch, bool unsafeOffer = false)
    {
        var previous = batches[batch];
        var publication = previous with { Paused = true, Unsafe = previous.Unsafe || unsafeOffer };
        batches[batch] = publication;
        RecordBatchChange(actor, batch, publication);
    }

    public void PauseBag(Guid staffId, Guid bagId)
    {
        RequireAssignedStaff(staffId);
        lock (inventoryLock)
        {
            PauseBagCore(staffId, bagId);
        }
    }

    private void PauseBagCore(Guid actor, Guid bagId, bool unsafeOffer = false)
    {
        var previous = bags[bagId];
        var publication = previous with { Paused = true, Unsafe = previous.Unsafe || unsafeOffer };
        bags[bagId] = publication;
        RecordBagChange(actor, bagId, publication);
    }

    public BranchOffers ListOffers()
    {
        lock (inventoryLock)
        {
            var now = LocalNow();
            var availableItems = new List<IndividualOffer>();
            var availableBags = new List<SurpriseBagOffer>();
            foreach (var (batch, publication) in batches)
            {
                var window = EligibleWindow(publication.Details, now);
                if (!publication.Paused && publication.Stock.Available > 0 && window is not null)
                {
                    availableItems.Add(new IndividualOffer(batch, publication.Details, window,
                        publication.Stock.Available, publication.Stock.UnitPrice));
                }
            }

            foreach (var (bagId, publication) in bags)
            {
                var ingredients = TransferredBatches(bagId).ToArray();
                var cutoff = ingredients.Min(batch => (DateTime?)BatchCutoff(batch, batches[batch]));
                var window = EligibleWindow(publication.Details, now, cutoff);
                if (!publication.Paused && publication.Stock.Available > 0 && window is not null && ingredients.All(key => !batches[key].Unsafe))
                {
                    var details = publication.Details;
                    var allergens = ingredients.Select(batch => batches[batch].Details.AllergenInformation)
                        .Prepend(details.AllergenInformation)
                        .Where(information => !string.IsNullOrWhiteSpace(information))
                        .Distinct(StringComparer.OrdinalIgnoreCase);
                    var knownAllergens = string.Join(", ", allergens);
                    details = details with
                    {
                        AllergenInformation = knownAllergens.Length == 0 ? null : knownAllergens,
                        SafeCutoff = cutoff is { } ingredientCutoff && ingredientCutoff < details.SafeCutoff
                            ? ingredientCutoff : details.SafeCutoff
                    };
                    availableBags.Add(new SurpriseBagOffer(bagId, details, window,
                        publication.Stock.Available, publication.Stock.UnitPrice));
                }
            }

            return new BranchOffers(branch, availableItems, availableBags);
        }
    }

    public BatchAvailability GetBatch(Guid staffId, BatchKey batch)
    {
        RequireAssignedStaff(staffId);
        lock (inventoryLock)
        {
            return batches[batch].Stock;
        }
    }

    public BagAvailability GetBag(Guid staffId, Guid bagId)
    {
        RequireAssignedStaff(staffId);
        lock (inventoryLock)
        {
            return bags[bagId].Stock;
        }
    }

    public int GetTransferredUnits(Guid staffId, BatchKey batch, Guid bagId)
    {
        RequireAssignedStaff(staffId);
        lock (inventoryLock)
        {
            return transferredUnits.GetValueOrDefault((batch, bagId));
        }
    }

    public IReadOnlyList<OfferChange> GetOfferChanges(Guid staffId)
    {
        RequireAssignedStaff(staffId);
        lock (inventoryLock)
        {
            return offerChanges.ToArray();
        }
    }

    public bool TryReserveUnit(BatchKey batch)
    {
        lock (inventoryLock)
        {
            if (!batches.TryGetValue(batch, out var publication) || publication.Paused ||
                publication.Stock.Available == 0 || EligibleWindow(publication.Details, LocalNow()) is null)
            {
                return false;
            }

            var stock = publication.Stock with { Available = publication.Stock.Available - 1, Reserved = publication.Stock.Reserved + 1 };
            batches[batch] = publication with { Stock = stock };
            return true;
        }
    }

    public bool TryTransferUnit(Guid staffId, BatchKey batch, Guid bagId)
    {
        RequireAssignedStaff(staffId);
        lock (inventoryLock)
        {
            if (!bags.TryGetValue(bagId, out var bag) || bag.Paused || bag.Stock.Available == 0 ||
                !batches.TryGetValue(batch, out var item) || item.Paused || item.Stock.Available == 0)
            {
                return false;
            }

            var now = LocalNow();
            var itemCutoff = BatchCutoff(batch, item);
            if (EligibleWindow(item.Details, now) is null ||
                EligibleWindow(bag.Details, now, EarliestTransferredCutoff(bagId)) is not { } bagWindow ||
                bagWindow.EndsAt > itemCutoff)
            {
                return false;
            }

            var transfer = (batch, bagId);
            transferredUnits[transfer] = transferredUnits.GetValueOrDefault(transfer) + 1;
            item = item with { Stock = item.Stock with { Available = item.Stock.Available - 1 } };
            batches[batch] = item;
            RecordBatchChange(staffId, batch, item);
            return true;
        }
    }

    private IEnumerable<BatchKey> TransferredBatches(Guid bagId) => transferredUnits.Keys
        .Where(transfer => transfer.Bag == bagId)
        .Select(transfer => transfer.Batch);

    private DateTime? EarliestTransferredCutoff(Guid bagId) => TransferredBatches(bagId)
        .Min(batch => (DateTime?)BatchCutoff(batch, batches[batch]));

    private static DateTime BatchCutoff(BatchKey batch, PublishedBatch publication)
    {
        var expiry = batch.ExpiryDate.ToDateTime(TimeOnly.MaxValue);
        return publication.Details.SafeCutoff < expiry ? publication.Details.SafeCutoff : expiry;
    }

    private PickupWindow? EligibleWindow(OfferDetails details, DateTime now, DateTime? ingredientCutoff = null)
    {
        return pickupWindows.TryGetValue(details.PickupDate, out var window) &&
            now < window.EndsAt && window.EndsAt <= details.SafeCutoff &&
            (ingredientCutoff is null || window.EndsAt <= ingredientCutoff)
            ? window : null;
    }

    private void RequireEligibleOffer(OfferDetails details, DateOnly? expiry = null, DateTime? ingredientCutoff = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(details.Name);
        if ((expiry is { } expiryDate && details.PickupDate > expiryDate) ||
            EligibleWindow(details, LocalNow(), ingredientCutoff) is null)
        {
            throw new InvalidOperationException("The offer needs an open pickup window within its safety and expiry limits.");
        }
    }

    private DateTime LocalNow() => TimeZoneInfo.ConvertTime(clock.GetUtcNow(), branch.TimeZone).DateTime;

    private static void ValidateStock(int quantity, decimal unitPrice)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(quantity);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(unitPrice);
    }

    private void RecordBatchChange(Guid staffId, BatchKey batch, PublishedBatch publication)
    {
        offerChanges.Add(new OfferChange(clock.GetUtcNow(), staffId, batch, null,
            publication.Stock.UnitPrice, publication.Stock.Available, publication.Paused));
    }

    private void RecordBagChange(Guid staffId, Guid bagId, PublishedBag publication)
    {
        offerChanges.Add(new OfferChange(clock.GetUtcNow(), staffId, null, bagId,
            publication.Stock.UnitPrice, publication.Stock.Available, publication.Paused));
    }

    internal void RequireAssignedStaff(Guid staffId)
    {
        if (!staff.Contains(staffId))
        {
            throw new UnauthorizedAccessException("Staff must be assigned to this branch.");
        }
    }

    internal sealed record PublishedBatch(OfferDetails Details, BatchAvailability Stock, bool Paused = false)
    {
        public bool Unsafe { get; init; }
    }

    internal sealed record PublishedBag(OfferDetails Details, BagAvailability Stock, bool Paused = false)
    {
        public int Reserved { get; init; }
        public bool Unsafe { get; init; }
    }
}
