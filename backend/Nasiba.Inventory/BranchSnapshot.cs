using System.Runtime.CompilerServices;

[assembly: InternalsVisibleTo("Nasiba.Api")]

namespace Nasiba.Inventory;

internal sealed record BranchSnapshot(Guid BranchId, string Name, string Address, string TimeZoneId,
    decimal? Latitude, decimal? Longitude, Guid[] Staff, DatedOpeningHours[] OpeningHours,
    PickupWindow[] Windows, BatchState[] Batches, BagState[] Bags, StockTransfer[] Transfers, OfferChange[] Changes)
{
    public CatalogProduct[] Catalog { get; init; } = [];
}

internal sealed record CatalogProduct(string Barcode, string Name, string Category, string Size, string? AllergenInformation);
internal sealed record DatedOpeningHours(DateOnly Date, TimeOnly Opens, TimeOnly Closes);
internal sealed record BatchState(BatchKey Key, BranchInventory.PublishedBatch Offer);
internal sealed record BagState(Guid Id, BranchInventory.PublishedBag Offer);
internal sealed record StockTransfer(BatchKey Batch, Guid BagId, int Quantity);
