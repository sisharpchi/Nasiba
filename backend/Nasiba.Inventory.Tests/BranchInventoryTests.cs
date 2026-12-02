using Xunit;

namespace Nasiba.Inventory.Tests;

public sealed class BranchInventoryTests
{
    private const string Barcode = "2000000000008";
    private static readonly Guid Staff = Guid.Parse("93ff0a96-1448-47fc-82c8-814fddb36f65");
    private static readonly BatchKey EarlyBatch = new(Barcode, new DateOnly(2026, 12, 2));
    private static readonly BatchKey LaterBatch = new(Barcode, new DateOnly(2026, 12, 5));

    private readonly BranchInventory inventory = BranchPublicationTests.CreateBranch(Staff);

    [Fact]
    public void SameBarcodeBatchesHaveSeparatePricesAndAllocations()
    {
        inventory.PublishBatch(Staff, EarlyBatch, BranchPublicationTests.Kefir, total: 20, allocated: 3, unitPrice: 5_000m);
        inventory.PublishBatch(Staff, LaterBatch, BranchPublicationTests.Kefir, total: 8, allocated: 2, unitPrice: 7_000m);

        Assert.Equal(new BatchAvailability(20, 3, 0, 5_000m), inventory.GetBatch(Staff, EarlyBatch));
        Assert.Equal(new BatchAvailability(8, 2, 0, 7_000m), inventory.GetBatch(Staff, LaterBatch));
    }

    [Fact]
    public void PreparedBagCountIsIndependentOfIndividualAvailability()
    {
        inventory.PublishBatch(Staff, EarlyBatch, BranchPublicationTests.Kefir, total: 20, allocated: 3, unitPrice: 5_000m);
        var bag = inventory.PublishBags(Staff, BranchPublicationTests.Bakery, prepared: 4, unitPrice: 15_000m);

        Assert.Equal(new BagAvailability(4, 15_000m), inventory.GetBag(Staff, bag));
        Assert.Equal(3, inventory.GetBatch(Staff, EarlyBatch).Available);
    }

    [Fact]
    public void BatchWithoutVerifiedExpiryCannotBePublished()
    {
        var undatedBatch = new BatchKey(Barcode, default);

        Assert.Throws<ArgumentOutOfRangeException>(() => inventory.PublishBatch(Staff, undatedBatch, BranchPublicationTests.Kefir, 20, 3, 5_000m));
        Assert.False(inventory.TryReserveUnit(undatedBatch));
    }

    [Fact]
    public void UnassignedStaffCannotReadPublishOrTransferStock()
    {
        var otherStaff = Guid.NewGuid();
        var otherBranch = BranchPublicationTests.CreateBranch(otherStaff);
        otherBranch.PublishBatch(otherStaff, EarlyBatch, BranchPublicationTests.Kefir, total: 9, allocated: 3, unitPrice: 6_000m);
        var bag = otherBranch.PublishBags(otherStaff, BranchPublicationTests.Bakery, prepared: 4, unitPrice: 15_000m);

        Assert.Throws<UnauthorizedAccessException>(() => otherBranch.PublishBatch(Staff, LaterBatch, BranchPublicationTests.Kefir, 20, 3, 5_000m));
        Assert.Throws<UnauthorizedAccessException>(() => otherBranch.PublishBags(Staff, BranchPublicationTests.Bakery, 4, 15_000m));
        Assert.Throws<UnauthorizedAccessException>(() => otherBranch.TryTransferUnit(Staff, EarlyBatch, bag));
        Assert.Throws<UnauthorizedAccessException>(() => otherBranch.GetBatch(Staff, EarlyBatch));
        Assert.Throws<UnauthorizedAccessException>(() => otherBranch.GetBag(Staff, bag));
        Assert.Throws<UnauthorizedAccessException>(() => otherBranch.GetTransferredUnits(Staff, EarlyBatch, bag));
        Assert.Equal(0, otherBranch.GetTransferredUnits(otherStaff, EarlyBatch, bag));
        Assert.Equal(3, otherBranch.GetBatch(otherStaff, EarlyBatch).Available);
    }

    [Fact]
    public void MovingOneUnitReducesIndividualAvailabilityAndPreservesBagCount()
    {
        inventory.PublishBatch(Staff, EarlyBatch, BranchPublicationTests.Kefir, total: 20, allocated: 3, unitPrice: 5_000m);
        var bag = inventory.PublishBags(Staff, BranchPublicationTests.Bakery, prepared: 4, unitPrice: 15_000m);

        Assert.True(inventory.TryTransferUnit(Staff, EarlyBatch, bag));

        Assert.Equal(new BatchAvailability(20, 2, 0, 5_000m), inventory.GetBatch(Staff, EarlyBatch));
        Assert.Equal(1, inventory.GetTransferredUnits(Staff, EarlyBatch, bag));
        Assert.Equal(4, inventory.GetBag(Staff, bag).Available);
    }

    [Fact]
    public void ReservedUnitCannotBeTransferred()
    {
        inventory.PublishBatch(Staff, EarlyBatch, BranchPublicationTests.Kefir, total: 20, allocated: 1, unitPrice: 5_000m);
        var bag = inventory.PublishBags(Staff, BranchPublicationTests.Bakery, prepared: 4, unitPrice: 15_000m);

        Assert.True(inventory.TryReserveUnit(EarlyBatch));
        Assert.False(inventory.TryTransferUnit(Staff, EarlyBatch, bag));

        Assert.Equal(new BatchAvailability(20, 0, 1, 5_000m), inventory.GetBatch(Staff, EarlyBatch));
        Assert.Equal(0, inventory.GetTransferredUnits(Staff, EarlyBatch, bag));
    }

    [Fact]
    public async Task TwoReservationAttemptsClaimTheLastBatchUnitOnce()
    {
        inventory.PublishBatch(Staff, EarlyBatch, BranchPublicationTests.Kefir, total: 20, allocated: 1, unitPrice: 5_000m);
        var start = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var firstReady = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var secondReady = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        Task<bool> AttemptReservation(TaskCompletionSource ready) => Task.Run(async () =>
        {
            ready.SetResult();
            await start.Task;
            return inventory.TryReserveUnit(EarlyBatch);
        });

        var firstAttempt = AttemptReservation(firstReady);
        var secondAttempt = AttemptReservation(secondReady);
        try
        {
            await Task.WhenAll(firstReady.Task, secondReady.Task).WaitAsync(TimeSpan.FromSeconds(10));
        }
        finally
        {
            start.SetResult();
        }

        var outcomes = await Task.WhenAll(firstAttempt, secondAttempt);

        Assert.Single(outcomes, succeeded => succeeded);
        Assert.Single(outcomes, succeeded => !succeeded);
        Assert.Equal(new BatchAvailability(20, 0, 1, 5_000m), inventory.GetBatch(Staff, EarlyBatch));
        Assert.Empty(inventory.ListOffers().Items);
    }

    [Fact]
    public async Task ConcurrentReservationAndTransferCountTheLastUnitOnce()
    {
        inventory.PublishBatch(Staff, EarlyBatch, BranchPublicationTests.Kefir, total: 20, allocated: 1, unitPrice: 5_000m);
        var bag = inventory.PublishBags(Staff, BranchPublicationTests.Bakery, prepared: 4, unitPrice: 15_000m);
        var start = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var reservationReady = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var transferReady = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        var reservation = Task.Run(async () =>
        {
            reservationReady.SetResult();
            await start.Task;
            return inventory.TryReserveUnit(EarlyBatch);
        });
        var transfer = Task.Run(async () =>
        {
            transferReady.SetResult();
            await start.Task;
            return inventory.TryTransferUnit(Staff, EarlyBatch, bag);
        });

        try
        {
            await Task.WhenAll(reservationReady.Task, transferReady.Task).WaitAsync(TimeSpan.FromSeconds(10));
        }
        finally
        {
            start.SetResult();
        }
        var outcomes = await Task.WhenAll(reservation, transfer);

        Assert.NotEqual(outcomes[0], outcomes[1]);
        Assert.Equal(0, inventory.GetBatch(Staff, EarlyBatch).Available);
        Assert.Equal(outcomes[0] ? 1 : 0, inventory.GetBatch(Staff, EarlyBatch).Reserved);
        Assert.Equal(outcomes[1] ? 1 : 0, inventory.GetTransferredUnits(Staff, EarlyBatch, bag));
    }
}
