using System.Text.Json.Serialization;
using Nasiba.Inventory;

namespace Nasiba.Api;

internal sealed record CreateBranchRequest(string Name, string Address, string TimeZoneId, Guid[] Staff,
    decimal? Latitude = null, decimal? Longitude = null);
internal sealed record AssignStaffRequest(Guid[] Staff);
internal sealed record RegisterProductRequest(string Name, string Category, string Size, string? AllergenInformation);
internal sealed record SetHoursRequest(DateOnly Date, [property: JsonRequired] TimeOnly Opens, [property: JsonRequired] TimeOnly Closes);
internal sealed record SetPickupWindowRequest(DateOnly Date, [property: JsonRequired] TimeOnly Start, [property: JsonRequired] TimeOnly End);
internal sealed record PublishBatchRequest(BatchKey Batch, OfferDetails Details,
    [property: JsonRequired] int Total, [property: JsonRequired] int Allocated, decimal UnitPrice);
internal sealed record PublishBagRequest(OfferDetails Details, [property: JsonRequired] int Prepared, decimal UnitPrice);
internal sealed record BatchRequest(BatchKey Batch);
internal sealed record TransferRequest(BatchKey Batch, Guid BagId);
internal sealed record BranchResponse(Guid Id, string Name, string Address, string TimeZoneId, decimal? Latitude, decimal? Longitude)
{
    public static BranchResponse From(BranchProfile branch) =>
        new(branch.Id, branch.Name, branch.Address, branch.TimeZone.Id, branch.Latitude, branch.Longitude);

    public static BranchResponse From(BranchSnapshot branch) =>
        new(branch.BranchId, branch.Name, branch.Address, branch.TimeZoneId, branch.Latitude, branch.Longitude);
}

internal sealed record PublicOffersResponse(BranchResponse Branch, IReadOnlyList<IndividualOffer> Items,
    IReadOnlyList<SurpriseBagOffer> Bags);
internal sealed record StaffInventoryResponse(BranchResponse Branch, DatedOpeningHours[] OpeningHours, PickupWindow[] Windows,
    BatchState[] Batches, BagState[] Bags, StockTransfer[] Transfers, OfferChange[] Changes);
