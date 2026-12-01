namespace Nasiba.Inventory;

public readonly record struct BatchKey(string Barcode, DateOnly ExpiryDate);

public sealed record BatchAvailability(int Total, int Available, int Reserved, decimal UnitPrice);

public sealed record BagAvailability(int Available, decimal UnitPrice);

public sealed class BranchInventory(IEnumerable<Guid> assignedStaff)
{
    private readonly HashSet<Guid> staff = [.. assignedStaff];
    private readonly Lock inventoryLock = new();
    private readonly Dictionary<BatchKey, BatchAvailability> batches = new();
    private readonly Dictionary<Guid, BagAvailability> bags = new();
    private readonly Dictionary<(BatchKey Batch, Guid Bag), int> transferredUnits = new();

    public void PublishBatch(Guid staffId, BatchKey batch, int total, int allocated, decimal unitPrice)
    {
        RequireAssignedStaff(staffId);
        ArgumentException.ThrowIfNullOrWhiteSpace(batch.Barcode);
        ArgumentOutOfRangeException.ThrowIfEqual(batch.ExpiryDate, default);
        ArgumentOutOfRangeException.ThrowIfNegative(total);
        ArgumentOutOfRangeException.ThrowIfNegative(allocated);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(allocated, total);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(unitPrice);

        lock (inventoryLock)
        {
            batches.Add(batch, new BatchAvailability(total, allocated, 0, unitPrice));
        }
    }

    public Guid PublishBags(Guid staffId, int prepared, decimal unitPrice)
    {
        RequireAssignedStaff(staffId);
        ArgumentOutOfRangeException.ThrowIfNegative(prepared);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(unitPrice);

        var bagId = Guid.NewGuid();
        lock (inventoryLock)
        {
            bags.Add(bagId, new BagAvailability(prepared, unitPrice));
        }

        return bagId;
    }

    public BatchAvailability GetBatch(Guid staffId, BatchKey batch)
    {
        RequireAssignedStaff(staffId);
        lock (inventoryLock)
        {
            return batches[batch];
        }
    }

    public BagAvailability GetBag(Guid staffId, Guid bagId)
    {
        RequireAssignedStaff(staffId);
        lock (inventoryLock)
        {
            return bags[bagId];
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

    public bool TryReserveUnit(BatchKey batch)
    {
        lock (inventoryLock)
        {
            if (!batches.TryGetValue(batch, out var stock) || stock.Available == 0)
            {
                return false;
            }

            batches[batch] = stock with { Available = stock.Available - 1, Reserved = stock.Reserved + 1 };
            return true;
        }
    }

    public bool TryTransferUnit(Guid staffId, BatchKey batch, Guid bagId)
    {
        RequireAssignedStaff(staffId);

        lock (inventoryLock)
        {
            if (!bags.ContainsKey(bagId) || !batches.TryGetValue(batch, out var stock) || stock.Available == 0)
            {
                return false;
            }

            var transfer = (batch, bagId);
            transferredUnits[transfer] = transferredUnits.GetValueOrDefault(transfer) + 1;
            batches[batch] = stock with { Available = stock.Available - 1 };
            return true;
        }
    }

    private void RequireAssignedStaff(Guid staffId)
    {
        if (!staff.Contains(staffId))
        {
            throw new UnauthorizedAccessException("Staff must be assigned to this branch.");
        }
    }
}
