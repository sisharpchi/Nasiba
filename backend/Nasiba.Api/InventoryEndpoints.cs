using System.Security.Claims;
using Nasiba.Inventory;

namespace Nasiba.Api;

internal static class InventoryEndpoints
{
    public static void MapInventory(this WebApplication app)
    {
        app.MapGet("/api/v1/offers", async (InventoryDatabase database, CancellationToken cancellationToken) =>
        {
            var branches = await database.ListOffers(cancellationToken);
            return Results.Ok(branches.Select(branch =>
                new PublicOffersResponse(BranchResponse.From(branch.Branch), branch.Items, branch.Bags)));
        }).AllowAnonymous();

        var operations = app.MapGroup("/api/v1/operations/branches").RequireAuthorization("PilotOperator");
        operations.MapPut("/{branchId:guid}", CreateBranch);
        operations.MapPut("/{branchId:guid}/staff", (Guid branchId, AssignStaffRequest request,
            InventoryDatabase database, CancellationToken cancellationToken) => database.Change(branchId, branch => Apply(() =>
        {
            ValidateStaff(request.Staff);
            branch.ReplaceStaff(request.Staff);
            return Results.NoContent();
        }), cancellationToken));

        var staff = app.MapGroup("/api/v1/staff/branches/{branchId:guid}").RequireAuthorization("AssignedStaff");
        staff.MapGet("/inventory", ReadStaffInventory);
        staff.MapGet("/catalog/{barcode}", async (Guid branchId, string barcode, ClaimsPrincipal user,
            InventoryDatabase database, CancellationToken ct) =>
        {
            var branch = await database.Read(branchId, ct);
            return branch is null ? Results.NotFound() : Apply(() =>
                branch.FindProduct(StaffId(user), barcode) is { } product ? Results.Ok(product) : Results.NotFound());
        });
        staff.MapPut("/catalog/{barcode}", (Guid branchId, string barcode, RegisterProductRequest request,
            ClaimsPrincipal user, InventoryDatabase database, CancellationToken ct) => Change(database, branchId, user,
            (branch, staffId) =>
            {
                var product = new CatalogProduct(barcode, request.Name, request.Category, request.Size, request.AllergenInformation);
                var created = branch.RegisterProduct(staffId, product);
                return Results.Json(product, statusCode: created ? StatusCodes.Status201Created : StatusCodes.Status200OK);
            }, ct));
        staff.MapPut("/opening-hours", (Guid branchId, SetHoursRequest request, ClaimsPrincipal user,
            InventoryDatabase database, CancellationToken ct) => Change(database, branchId, user, (branch, staffId) =>
        {
            branch.SetOpeningHours(staffId, request.Date, request.Opens, request.Closes);
            return Results.NoContent();
        }, ct));
        staff.MapPut("/pickup-windows", (Guid branchId, SetPickupWindowRequest request, ClaimsPrincipal user,
            InventoryDatabase database, CancellationToken ct) => Change(database, branchId, user, (branch, staffId) =>
        {
            branch.PublishPickupWindow(staffId, new PickupWindow(request.Date, request.Start, request.End));
            return Results.NoContent();
        }, ct));
        staff.MapPost("/batches", (Guid branchId, PublishBatchRequest request, ClaimsPrincipal user,
            InventoryDatabase database, CancellationToken ct) => Change(database, branchId, user, (branch, staffId) =>
        {
            ValidateDetails(request.Details);
            branch.PublishBatch(staffId, request.Batch, request.Details, request.Total, request.Allocated, request.UnitPrice);
            return Results.StatusCode(StatusCodes.Status201Created);
        }, ct));
        staff.MapPut("/batches", (Guid branchId, PublishBatchRequest request, ClaimsPrincipal user,
            InventoryDatabase database, CancellationToken ct) => Change(database, branchId, user, (branch, staffId) =>
        {
            ValidateDetails(request.Details);
            branch.EditBatch(staffId, request.Batch, request.Details, request.Total, request.Allocated, request.UnitPrice);
            return Results.NoContent();
        }, ct));
        staff.MapPost("/batches/pause", (Guid branchId, BatchRequest request, ClaimsPrincipal user,
            InventoryDatabase database, CancellationToken ct) => Change(database, branchId, user, (branch, staffId) =>
        {
            branch.PauseBatch(staffId, request.Batch);
            return Results.NoContent();
        }, ct));
        staff.MapPost("/bags", (Guid branchId, PublishBagRequest request, ClaimsPrincipal user,
            InventoryDatabase database, CancellationToken ct) => Change(database, branchId, user, (branch, staffId) =>
        {
            ValidateDetails(request.Details);
            var id = branch.PublishBags(staffId, request.Details, request.Prepared, request.UnitPrice);
            return Results.Json(new { id }, statusCode: StatusCodes.Status201Created);
        }, ct));
        staff.MapPut("/bags/{bagId:guid}", (Guid branchId, Guid bagId, PublishBagRequest request, ClaimsPrincipal user,
            InventoryDatabase database, CancellationToken ct) => Change(database, branchId, user, (branch, staffId) =>
        {
            ValidateDetails(request.Details);
            branch.EditBag(staffId, bagId, request.Details, request.Prepared, request.UnitPrice);
            return Results.NoContent();
        }, ct));
        staff.MapPost("/bags/{bagId:guid}/pause", (Guid branchId, Guid bagId, ClaimsPrincipal user,
            InventoryDatabase database, CancellationToken ct) => Change(database, branchId, user, (branch, staffId) =>
        {
            branch.PauseBag(staffId, bagId);
            return Results.NoContent();
        }, ct));
        staff.MapPost("/transfers", (Guid branchId, TransferRequest request, ClaimsPrincipal user,
            InventoryDatabase database, CancellationToken ct) => Change(database, branchId, user, (branch, staffId) =>
            branch.TryTransferUnit(staffId, request.Batch, request.BagId)
                ? Results.NoContent()
                : Results.Problem(statusCode: StatusCodes.Status409Conflict, detail: "The unit cannot be transferred."),
            ct));
    }

    private static async Task<IResult> CreateBranch(Guid branchId, CreateBranchRequest request,
        InventoryDatabase database, TimeProvider clock, CancellationToken cancellationToken)
    {
        BranchInventory branch;
        try
        {
            ValidateStaff(request.Staff);
            if (request.Latitude.HasValue != request.Longitude.HasValue ||
                request.Latitude is < -90 or > 90 || request.Longitude is < -180 or > 180)
            {
                throw new ArgumentException("Supply a valid latitude and longitude together.");
            }

            var profile = new BranchProfile(branchId, request.Name, request.Address,
                TimeZoneInfo.FindSystemTimeZoneById(request.TimeZoneId))
            {
                Latitude = request.Latitude,
                Longitude = request.Longitude
            };
            branch = new BranchInventory(profile, request.Staff, clock);
        }
        catch (Exception exception) when (exception is ArgumentException or TimeZoneNotFoundException or InvalidTimeZoneException)
        {
            return Results.Problem(statusCode: StatusCodes.Status400BadRequest, detail: exception.Message);
        }

        return await database.Create(branch, cancellationToken)
            ? Results.StatusCode(StatusCodes.Status201Created)
            : Results.Problem(statusCode: StatusCodes.Status409Conflict, detail: "The branch already exists.");
    }

    private static async Task<IResult> ReadStaffInventory(Guid branchId, ClaimsPrincipal user,
        InventoryDatabase database, CancellationToken cancellationToken)
    {
        var branch = await database.Read(branchId, cancellationToken);
        if (branch is null)
        {
            return Results.NotFound();
        }

        return Apply(() =>
        {
            branch.RequireAssignedStaff(StaffId(user));
            var snapshot = branch.Capture();
            return Results.Ok(new StaffInventoryResponse(BranchResponse.From(snapshot), snapshot.OpeningHours,
                snapshot.Windows, snapshot.Batches, snapshot.Bags, snapshot.Transfers, snapshot.Changes));
        });
    }

    private static Task<IResult> Change(InventoryDatabase database, Guid branchId, ClaimsPrincipal user,
        Func<BranchInventory, Guid, IResult> operation, CancellationToken cancellationToken) =>
        database.Change(branchId, branch => Apply(() =>
        {
            var staffId = StaffId(user);
            branch.RequireAssignedStaff(staffId);
            return operation(branch, staffId);
        }), cancellationToken);

    private static Guid StaffId(ClaimsPrincipal user) => Guid.Parse(user.FindFirst("sub")!.Value);

    private static void ValidateDetails(OfferDetails details)
    {
        ArgumentNullException.ThrowIfNull(details);
        if (details.SafeCutoff.Kind != DateTimeKind.Unspecified)
        {
            throw new ArgumentException("The safety cutoff must be a branch-local date and time without an offset.");
        }
    }

    private static void ValidateStaff(Guid[] staff)
    {
        ArgumentNullException.ThrowIfNull(staff);
        if (staff.Contains(Guid.Empty))
        {
            throw new ArgumentException("Staff subjects must be non-empty UUIDs.");
        }
    }

    private static IResult Apply(Func<IResult> operation)
    {
        try
        {
            return operation();
        }
        catch (UnauthorizedAccessException)
        {
            return Results.Forbid();
        }
        catch (KeyNotFoundException)
        {
            return Results.NotFound();
        }
        catch (ArgumentException exception)
        {
            return Results.Problem(statusCode: StatusCodes.Status400BadRequest, detail: exception.Message);
        }
        catch (InvalidOperationException exception)
        {
            return Results.Problem(statusCode: StatusCodes.Status409Conflict, detail: exception.Message);
        }
    }
}
