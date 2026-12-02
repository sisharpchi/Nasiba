namespace Nasiba.Inventory;

public sealed record BranchProfile(Guid Id, string Name, string Address, TimeZoneInfo TimeZone)
{
    public decimal? Latitude { get; init; }
    public decimal? Longitude { get; init; }
}

public sealed record PickupWindow(DateOnly Date, TimeOnly Start, TimeOnly End)
{
    internal DateTime EndsAt => Date.ToDateTime(End);
}

public sealed record OfferDetails(string Name, DateOnly PickupDate, DateTime SafeCutoff, string? AllergenInformation = null)
{
    public string? Category { get; init; }
    public string? Size { get; init; }
}

public sealed record IndividualOffer(BatchKey Batch, OfferDetails Details, PickupWindow Pickup, int Available, decimal UnitPrice);

public sealed record SurpriseBagOffer(Guid Id, OfferDetails Details, PickupWindow Pickup, int Available, decimal UnitPrice);

public sealed record BranchOffers(BranchProfile Branch, IReadOnlyList<IndividualOffer> Items, IReadOnlyList<SurpriseBagOffer> Bags);

public sealed record OfferChange(DateTimeOffset RecordedAt, Guid StaffId, BatchKey? Batch, Guid? BagId,
    decimal UnitPrice, int Available, bool Paused);
