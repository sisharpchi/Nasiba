namespace Nasiba.Inventory;

internal sealed record StockRequest(Guid BranchId, BatchKey? Batch, Guid? BagId, int Quantity);
internal sealed record HeldStock(StockRequest Offer, string Name, decimal UnitPrice);

public sealed partial class BranchInventory
{
    internal BranchProfile Profile => branch;

    internal (PickupWindow Window, HeldStock[] Lines) HoldStock(StockRequest[] requests)
    {
        lock (inventoryLock)
        {
            var offers = ListOffers();
            var lines = new List<HeldStock>();
            PickupWindow? window = null;
            foreach (var request in requests)
            {
                if (request.BranchId != branch.Id || request.Quantity <= 0 ||
                    request.Batch.HasValue == request.BagId.HasValue)
                {
                    throw new ArgumentException("Each line must select one offer and a positive quantity from this branch.");
                }

                var item = request.Batch is { } batch ? offers.Items.SingleOrDefault(offer => offer.Batch == batch) : null;
                var bag = request.BagId is { } bagId ? offers.Bags.SingleOrDefault(offer => offer.Id == bagId) : null;
                if ((item?.Available ?? bag?.Available ?? 0) < request.Quantity)
                {
                    throw new InvalidOperationException("An offer is sold out or unavailable.");
                }

                var pickup = item?.Pickup ?? bag!.Pickup;
                if (window is not null && window != pickup)
                {
                    throw new InvalidOperationException("All selected offers must share a dated pickup window.");
                }

                window = pickup;
                lines.Add(new HeldStock(request, item?.Details.Name ?? bag!.Details.Name, item?.UnitPrice ?? bag!.UnitPrice));
            }

            if (window is null)
            {
                throw new ArgumentException("Select at least one offer.");
            }

            foreach (var line in lines)
            {
                ChangeHeldStock(line.Offer, hold: true, resell: false);
            }

            return (window, [.. lines]);
        }
    }

    internal void FinishStock(HeldStock[] lines, bool resell)
    {
        lock (inventoryLock)
        {
            foreach (var line in lines)
            {
                ChangeHeldStock(line.Offer, hold: false, resell: resell);
            }
        }
    }

    internal bool IsSafeAt(StockRequest stock, DateTime localTime)
    {
        lock (inventoryLock)
        {
            if (stock.Batch is { } batch)
            {
                var item = batches[batch];
                return !item.Unsafe && localTime < BatchCutoff(batch, item);
            }

            var bag = bags[stock.BagId!.Value];
            return !bag.Unsafe && localTime < bag.Details.SafeCutoff &&
                TransferredBatches(stock.BagId.Value).All(key =>
                    !batches[key].Unsafe && localTime < BatchCutoff(key, batches[key]));
        }
    }

    internal bool ContainsBatch(StockRequest offer, BatchKey batch)
    {
        lock (inventoryLock)
        {
            return offer.Batch == batch ||
                offer.BagId is { } bagId && transferredUnits.ContainsKey((batch, bagId));
        }
    }

    internal void SuspendUnsafeOffer(Guid actor, BatchKey? batch, Guid? bagId)
    {
        lock (inventoryLock)
        {
            if (batch is { } key)
            {
                PauseBatchCore(actor, key, unsafeOffer: true);
            }
            else
            {
                PauseBagCore(actor, bagId!.Value, unsafeOffer: true);
            }
        }
    }

    private void ChangeHeldStock(StockRequest request, bool hold, bool resell)
    {
        var quantity = request.Quantity;
        if (request.Batch is { } batch)
        {
            var publication = batches[batch];
            var stock = publication.Stock;
            batches[batch] = publication with
            {
                Stock = stock with
                {
                    Reserved = stock.Reserved + (hold ? quantity : -quantity),
                    Available = stock.Available + (hold ? -quantity : resell ? quantity : 0),
                    Total = stock.Total - (!hold && !resell ? quantity : 0)
                }
            };
            return;
        }

        var bagId = request.BagId!.Value;
        var bag = bags[bagId];
        var updatedBag = bag with
        {
            Reserved = bag.Reserved + (hold ? quantity : -quantity),
            Stock = bag.Stock with { Available = bag.Stock.Available + (hold ? -quantity : resell ? quantity : 0) }
        };
        bags[bagId] = updatedBag;
        if (!hold && !resell && updatedBag.Stock.Available == 0 && updatedBag.Reserved == 0)
        {
            ConsumeTransferredIngredients(bagId);
        }
    }

    // Transfers identify the prepared bag offer. Keep the shared ingredient allocation until its last bag leaves.
    private void ConsumeTransferredIngredients(Guid bagId)
    {
        foreach (var batch in TransferredBatches(bagId).ToArray())
        {
            var publication = batches[batch];
            var quantity = transferredUnits[(batch, bagId)];
            transferredUnits.Remove((batch, bagId));
            batches[batch] = publication with { Stock = publication.Stock with { Total = publication.Stock.Total - quantity } };
        }
    }
}
