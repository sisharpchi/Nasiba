using Xunit;

namespace Nasiba.Inventory.Tests;

public sealed class BranchPublicationTests
{
    internal static readonly DateOnly PickupDate = new(2026, 12, 2);
    internal static readonly PickupWindow Evening = new(PickupDate, new TimeOnly(18, 0), new TimeOnly(20, 0));
    internal static readonly OfferDetails Kefir = new("Kefir", PickupDate, PickupDate.ToDateTime(new TimeOnly(20, 0)), "Milk");
    internal static readonly OfferDetails Bakery = new("Bakery", PickupDate, PickupDate.ToDateTime(new TimeOnly(21, 0)), "Wheat");
    private static readonly Guid Staff = Guid.NewGuid();
    private static readonly BatchKey Early = new("2000000000008", PickupDate);
    private static readonly BatchKey Later = new(Early.Barcode, PickupDate.AddDays(3));

    [Fact]
    public void BothOfferTypesShowTheDatedBranchWindowAndTheirOwnAvailability()
    {
        var inventory = CreateBranch(Staff);
        inventory.PublishBatch(Staff, Early, Kefir, total: 20, allocated: 3, unitPrice: 5_000m);
        inventory.PublishBatch(Staff, Later, Kefir, total: 8, allocated: 2, unitPrice: 7_000m);
        var bag = inventory.PublishBags(Staff, Bakery, prepared: 4, unitPrice: 15_000m);

        var offers = inventory.ListOffers();
        Assert.Equal("Synthetic branch", offers.Branch.Name);
        Assert.Equal(20, inventory.GetBatch(Staff, Early).Total);
        Assert.Contains(new IndividualOffer(Early, Kefir, Evening, 3, 5_000m), offers.Items);
        Assert.Contains(new IndividualOffer(Later, Kefir, Evening, 2, 7_000m), offers.Items);
        Assert.Equal(new SurpriseBagOffer(bag, Bakery, Evening, 4, 15_000m), Assert.Single(offers.Bags));

        Assert.True(inventory.TryTransferUnit(Staff, Early, bag));
        offers = inventory.ListOffers();
        Assert.Equal(2, Assert.Single(offers.Items, offer => offer.Batch == Early).Available);
        var transferredBag = Assert.Single(offers.Bags);
        Assert.Equal(4, transferredBag.Available);
        Assert.Equal("Wheat, Milk", transferredBag.Details.AllergenInformation);
        Assert.Equal(Kefir.SafeCutoff, transferredBag.Details.SafeCutoff);
        Assert.Equal(1, inventory.GetTransferredUnits(Staff, Early, bag));
    }

    [Fact]
    public void StaffCanEditAndPauseBothOfferTypesWithAnAuditRecord()
    {
        var inventory = CreateBranch(Staff);
        inventory.PublishBatch(Staff, Early, Kefir, 20, 3, 5_000m);
        var bag = inventory.PublishBags(Staff, Bakery, 4, 15_000m);
        Assert.True(inventory.TryReserveUnit(Early));
        Assert.True(inventory.TryTransferUnit(Staff, Early, bag));

        Assert.Throws<ArgumentOutOfRangeException>(() => inventory.EditBatch(Staff, Early, Kefir, 20, 0, 6_000m));
        Assert.Throws<ArgumentOutOfRangeException>(() => inventory.EditBatch(Staff, Early, Kefir, 4, 4, 6_000m));
        inventory.EditBatch(Staff, Early, Kefir, 20, 4, 6_000m);
        inventory.EditBag(Staff, bag, Bakery with { Name = "Pastry" }, 2, 12_000m);

        var offers = inventory.ListOffers();
        Assert.Equal(new IndividualOffer(Early, Kefir, Evening, 3, 6_000m), Assert.Single(offers.Items));
        var updatedBag = Assert.Single(offers.Bags);
        Assert.Equal(2, updatedBag.Available);
        Assert.Equal(12_000m, updatedBag.UnitPrice);
        Assert.Equal("Pastry", updatedBag.Details.Name);

        inventory.PauseBatch(Staff, Early);
        inventory.PauseBag(Staff, bag);

        Assert.Empty(inventory.ListOffers().Items);
        Assert.Empty(inventory.ListOffers().Bags);
        Assert.False(inventory.TryReserveUnit(Early));
        Assert.Contains(inventory.GetOfferChanges(Staff), change => change.Batch == Early && change.Paused && change.UnitPrice == 6_000m);
        Assert.Contains(inventory.GetOfferChanges(Staff), change => change.BagId == bag && change.Paused && change.UnitPrice == 12_000m);
    }

    [Theory]
    [InlineData(8, 20)]
    [InlineData(18, 23)]
    [InlineData(20, 20)]
    public void PickupWindowMustBeOrderedAndWithinBranchHours(int start, int end)
    {
        var inventory = CreateBranch(Staff);

        Assert.Throws<ArgumentException>(() => inventory.PublishPickupWindow(Staff, new PickupWindow(PickupDate, new(start, 0), new(end, 0))));
    }

    [Fact]
    public void OfferMustFitItsPickupWindowAndVerifiedExpiry()
    {
        var inventory = CreateBranch(Staff);
        var earlyCutoff = PickupDate.ToDateTime(new TimeOnly(19, 0));

        Assert.Throws<InvalidOperationException>(() => inventory.PublishBatch(Staff, Early, Kefir with { SafeCutoff = earlyCutoff }, 20, 3, 5_000m));
        Assert.Throws<InvalidOperationException>(() => inventory.PublishBags(Staff, Bakery with { SafeCutoff = earlyCutoff }, 4, 15_000m));
        Assert.Throws<InvalidOperationException>(() => inventory.PublishBatch(Staff, Early with { ExpiryDate = PickupDate.AddDays(-1) }, Kefir, 20, 3, 5_000m));
        Assert.Empty(inventory.ListOffers().Items);
        Assert.Empty(inventory.ListOffers().Bags);
    }

    [Fact]
    public void ScheduleChangesApplyToCurrentListingsAndPreservePriorWindowSnapshots()
    {
        var inventory = CreateBranch(Staff);
        inventory.PublishBatch(Staff, Early, Kefir, 20, 3, 5_000m);
        var bag = inventory.PublishBags(Staff, Bakery, 4, 15_000m);
        Assert.True(inventory.TryTransferUnit(Staff, Early, bag));
        var previous = inventory.ListOffers();
        var narrowed = Evening with { Start = new TimeOnly(19, 0) };

        inventory.PublishPickupWindow(Staff, narrowed);

        Assert.Equal(Evening, Assert.Single(previous.Items).Pickup);
        Assert.Equal(narrowed, Assert.Single(inventory.ListOffers().Items).Pickup);
        Assert.Equal(narrowed, Assert.Single(inventory.ListOffers().Bags).Pickup);

        inventory.PublishPickupWindow(Staff, narrowed with { End = new TimeOnly(21, 0) });

        Assert.Empty(inventory.ListOffers().Items);
        Assert.Empty(inventory.ListOffers().Bags);
        Assert.False(inventory.TryReserveUnit(Early));
    }

    [Fact]
    public void TransferCannotAddAnIngredientThatExpiresBeforeTheBagWindowEnds()
    {
        var inventory = CreateBranch(Staff);
        inventory.PublishBatch(Staff, Early, Kefir, 20, 3, 5_000m);
        var nextDay = PickupDate.AddDays(1);
        inventory.SetOpeningHours(Staff, nextDay, new(9, 0), new(22, 0));
        inventory.PublishPickupWindow(Staff, Evening with { Date = nextDay });
        var bag = inventory.PublishBags(Staff, Bakery with { PickupDate = nextDay, SafeCutoff = Bakery.SafeCutoff.AddDays(1) }, 4, 15_000m);

        Assert.False(inventory.TryTransferUnit(Staff, Early, bag));
        Assert.Equal(0, inventory.GetTransferredUnits(Staff, Early, bag));
        Assert.Equal(3, inventory.GetBatch(Staff, Early).Available);
    }

    [Fact]
    public void CutoffUsesTheBranchClockAndExcludesTheEndOfTheWindow()
    {
        var clock = new BranchTestClock();
        var inventory = CreateBranch(Staff, clock);
        inventory.PublishBatch(Staff, Early, Kefir, 20, 3, 5_000m);
        clock.Now = new DateTimeOffset(2026, 12, 2, 14, 59, 59, TimeSpan.Zero);
        Assert.Single(inventory.ListOffers().Items);

        clock.Now = clock.Now.AddSeconds(1);

        Assert.Empty(inventory.ListOffers().Items);
        Assert.False(inventory.TryReserveUnit(Early));
    }

    [Fact]
    public void UnassignedStaffCannotPublishWindowsOrChangeOffers()
    {
        var inventory = CreateBranch(Staff);
        inventory.PublishBatch(Staff, Early, Kefir, 20, 3, 5_000m);
        var bag = inventory.PublishBags(Staff, Bakery, 4, 15_000m);
        var otherStaff = Guid.NewGuid();

        Assert.Throws<UnauthorizedAccessException>(() => inventory.SetOpeningHours(otherStaff, PickupDate, new(9, 0), new(20, 0)));
        Assert.Throws<UnauthorizedAccessException>(() => inventory.PublishPickupWindow(otherStaff, Evening));
        Assert.Throws<UnauthorizedAccessException>(() => inventory.EditBatch(otherStaff, Early, Kefir, 20, 3, 1m));
        Assert.Throws<UnauthorizedAccessException>(() => inventory.EditBag(otherStaff, bag, Bakery, 4, 1m));
        Assert.Throws<UnauthorizedAccessException>(() => inventory.PauseBatch(otherStaff, Early));
        Assert.Throws<UnauthorizedAccessException>(() => inventory.PauseBag(otherStaff, bag));
        Assert.Throws<UnauthorizedAccessException>(() => inventory.GetOfferChanges(otherStaff));
        Assert.Single(inventory.ListOffers().Items);
        Assert.Single(inventory.ListOffers().Bags);
    }

    internal static BranchInventory CreateBranch(Guid staff, TimeProvider? clock = null)
    {
        var branch = new BranchProfile(Guid.NewGuid(), "Synthetic branch", "Example address", TimeZoneInfo.FindSystemTimeZoneById("Asia/Tashkent"));
        var inventory = new BranchInventory(branch, [staff], clock ?? new BranchTestClock());
        inventory.SetOpeningHours(staff, PickupDate, new TimeOnly(9, 0), new TimeOnly(22, 0));
        inventory.PublishPickupWindow(staff, Evening);
        return inventory;
    }

    private sealed class BranchTestClock : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = new(2026, 12, 2, 11, 0, 0, TimeSpan.Zero);

        public override DateTimeOffset GetUtcNow() => Now;
    }
}
