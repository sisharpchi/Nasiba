using System.Security.Claims;
using Nasiba.Inventory;

namespace Nasiba.Api;

internal static class ReservationEndpoints
{
    public static void MapReservations(this WebApplication app)
    {
        const string staffPrefix = "/api/v1/staff/branches/{branchId:guid}";
        var customers = app.MapGroup("/api/v1/branches/{branchId:guid}/reservations")
            .RequireAuthorization(policy => policy.RequireRole("customer"));
        var staff = app.MapGroup(staffPrefix).RequireAuthorization("AssignedStaff");

        customers.AddEndpointFilter(async (context, next) =>
        {
            context.HttpContext.Response.Headers.CacheControl = "no-store";
            return await next(context);
        });
        customers.MapPost("", Create);
        customers.MapGet("/{reservationId:guid}", (Guid branchId, Guid reservationId, ClaimsPrincipal user,
            InventoryDatabase db, TimeProvider clock, CancellationToken ct) =>
            WithOwner(db, clock, branchId, reservationId, Subject(user), (order, _) => Results.Ok(CustomerView(order)), ct));
        customers.MapGet("/{reservationId:guid}/qr", (Guid branchId, Guid reservationId, ClaimsPrincipal user,
            InventoryDatabase db, TimeProvider clock, CancellationToken ct) =>
            WithOwner(db, clock, branchId, reservationId, Subject(user), (order, _) =>
                Results.Ok(new { token = order.PickupToken, status = order.Status.ToString() }), ct));
        customers.MapGet("/{reservationId:guid}/notifications",
            (Guid branchId, Guid reservationId, ClaimsPrincipal user, InventoryDatabase db, TimeProvider clock, CancellationToken ct) =>
                db.Change(branchId, async (_, store) =>
                {
                    if (await store.Find(branchId, reservationId) is not { } order || order.CustomerId != Subject(user))
                    {
                        return Results.NotFound();
                    }

                    await store.ApplyDeadline(order, clock.GetUtcNow());
                    return Results.Ok(await store.ReadNotificationKinds(reservationId));
                }, ct));
        customers.MapGet("/{reservationId:guid}/cancellation", (Guid branchId, Guid reservationId, ClaimsPrincipal user,
            InventoryDatabase db, TimeProvider clock, IConfiguration config, CancellationToken ct) =>
            WithOwner(db, clock, branchId, reservationId, Subject(user), (order, now) =>
            {
                var eligible = ReadPolicy(config) is not null && order.CanCancel(now);
                var refundAmount = eligible && ReadPolicy(config)?.RefundPaidCancellation == true
                    ? order.Payments.SingleOrDefault(payment => payment.Status == PaymentStatus.Accepted)?.Amount ?? 0 : 0;
                return Results.Ok(new { eligible, cutoff = order.PickupStarts, refundAmount });
            }, ct));
        customers.MapPost("/{reservationId:guid}/cancellation", (Guid branchId, Guid reservationId, ClaimsPrincipal user,
            InventoryDatabase db, TimeProvider clock, IConfiguration config, CancellationToken ct) =>
            WithOwner(db, clock, branchId, reservationId, Subject(user), (order, now) =>
            {
                if (order.ClosureReason == "CustomerCancelled")
                {
                    return Results.Ok(CustomerView(order));
                }

                var policy = ReadPolicy(config);
                if (policy is null || !order.CanCancel(now))
                {
                    return Conflict("Cancellation is unavailable.");
                }

                order.Cancel("CustomerCancelled", policy.RefundPaidCancellation);
                return Results.Ok(CustomerView(order));
            }, ct));

        staff.MapGet("/reservations", Queue);
        staff.MapPost("/reservations/{reservationId:guid}/ready", Ready);
        staff.MapPost("/reservations/{reservationId:guid}/cancel", CancelByBranch);
        staff.MapPost("/reservations/{reservationId:guid}/stock-recheck", Recheck);
        staff.MapPost("/unsafe-offer", (Guid branchId, UnsafeOffer request, ClaimsPrincipal user, InventoryDatabase db,
            TimeProvider clock, CancellationToken ct) => WithStaff(db, branchId, Subject(user),
            (branch, store) => SuspendUnsafe(branch, store, request, Subject(user), clock.GetUtcNow()), ct));
        app.MapPost("/api/v1/operations/branches/{branchId:guid}/unsafe-offer",
            (Guid branchId, UnsafeOffer request, ClaimsPrincipal user, InventoryDatabase db, TimeProvider clock, CancellationToken ct) =>
                db.Change(branchId, (branch, store) => SuspendUnsafe(branch, store, request, Subject(user), clock.GetUtcNow()), ct))
            .RequireAuthorization("PilotOperator");
        staff.MapPost("/pickup/scan", Scan);
        staff.MapPost("/pickup/handover", Handover);
        staff.MapPost("/reservations/{reservationId:guid}/reconcile-handover", Reconcile)
            .RequireAuthorization(policy => policy.RequireRole("shift-lead"));

        if (app.Environment.IsEnvironment("Testing"))
        {
            app.MapPost("/api/test/branches/{branchId:guid}/reservations/{reservationId:guid}/payment-events",
                (Guid branchId, Guid reservationId, VerifiedProviderEvent request, InventoryDatabase db, TimeProvider clock,
                    CancellationToken ct) => ReservationPayments.Apply(db, clock, "synthetic", branchId, reservationId, request, ct))
                .RequireAuthorization(policy => policy.RequireRole("test-payment-provider"));
        }
    }

    private static Task<IResult> Create(Guid branchId, CreateReservation request, ClaimsPrincipal user,
        InventoryDatabase db, TimeProvider clock, IConfiguration config, CancellationToken ct) =>
        db.Change(branchId, async (branch, store) =>
        {
            if (request.RequestId == Guid.Empty || request.Lines is not { Length: > 0 and <= 50 } ||
                request.Lines.Any(line => line is null || line.BranchId != branchId) ||
                request.Lines.GroupBy(line => (line.Batch, line.BagId)).Any(group => group.Count() > 1))
            {
                return Results.BadRequest();
            }

            var customerId = Subject(user);
            await store.LockRequest(customerId);
            if (await store.FindRequest(customerId, request.RequestId) is { } previous)
            {
                if (previous.BranchId != branchId || previous.Lines.Length != request.Lines.Length ||
                    !previous.Lines.Select(line => line.Offer).ToHashSet().SetEquals(request.Lines))
                {
                    return Conflict("The request identifier already belongs to a different selection.");
                }

                previous.CloseAtDeadline(clock.GetUtcNow());
                await store.Save(previous);
                return Results.Ok(CustomerView(previous));
            }

            var policy = ReadPolicy(config);
            if (policy is null)
            {
                return Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
            }

            try
            {
                var now = clock.GetUtcNow();
                var (window, lines) = branch.HoldStock(request.Lines);
                var zone = branch.Profile.TimeZone;
                var start = ToUtc(window.Date.ToDateTime(window.Start), zone);
                var end = ToUtc(window.Date.ToDateTime(window.End), zone);
                var hold = now.AddMinutes(policy.HoldMinutes);
                var order = new Reservation
                {
                    BranchId = branchId,
                    CustomerId = customerId,
                    RequestId = request.RequestId,
                    Lines = lines,
                    Pickup = window,
                    PickupStarts = start,
                    PickupEnds = end,
                    HoldUntil = hold < start ? hold : start,
                    Total = lines.Sum(line => line.Offer.Quantity * line.UnitPrice)
                };
                if (order.HoldUntil <= now)
                {
                    return Conflict("The reservation window has closed.");
                }

                await store.Save(order);
                return Results.Json(CustomerView(order), statusCode: StatusCodes.Status201Created);
            }
            catch (ArgumentException exception)
            {
                return Results.Problem(statusCode: 400, detail: exception.Message);
            }
            catch (InvalidOperationException exception)
            {
                return Conflict(exception.Message);
            }
            catch (OverflowException)
            {
                return Conflict("The reservation total is outside the supported range.");
            }
        }, ct);

    private static Task<IResult> Queue(Guid branchId, ClaimsPrincipal user, InventoryDatabase db, TimeProvider clock,
        CancellationToken ct) =>
        WithStaff(db, branchId, Subject(user), async (_, store) =>
        {
            var orders = await store.ReadBranch(branchId);
            var now = clock.GetUtcNow();
            foreach (var order in orders)
            {
                var before = order.Status;
                order.CloseAtDeadline(now);
                if (before != order.Status)
                {
                    await store.Save(order);
                }
            }

            return Results.Ok(orders.Where(order => order.Status is ReservationStatus.Paid or ReservationStatus.Ready ||
                NeedsRecheck(order)).Select(StaffView));
        }, ct);

    private static Task<IResult> Ready(Guid branchId, Guid reservationId, ClaimsPrincipal user, InventoryDatabase db,
        TimeProvider clock, CancellationToken ct) =>
        WithStaffOrder(db, clock, branchId, reservationId, Subject(user), (branch, order, now) =>
        {
            if (order.Status == ReservationStatus.Ready)
            {
                return Results.Ok(StaffView(order));
            }

            if (order.Status != ReservationStatus.Paid || !Safe(branch, order, now))
            {
                return Conflict("Preparation requires a verified payment and safe stock.");
            }

            order.Status = ReservationStatus.Ready;
            return Results.Ok(StaffView(order));
        }, ct);

    private static Task<IResult> CancelByBranch(Guid branchId, Guid reservationId, ClaimsPrincipal user,
        InventoryDatabase db, TimeProvider clock, CancellationToken ct) =>
        WithStaffOrder(db, clock, branchId, reservationId, Subject(user), (_, order, _) =>
        {
            if (order.ClosureReason == "BranchCannotFulfill")
            {
                return Results.Ok(StaffView(order));
            }

            if (order.Status is not (ReservationStatus.AwaitingPayment or ReservationStatus.Paid or ReservationStatus.Ready))
            {
                return Conflict("The reservation is already closed.");
            }

            order.Cancel("BranchCannotFulfill", refundPaid: true);
            return Results.Ok(StaffView(order));
        }, ct);

    private static Task<IResult> Recheck(Guid branchId, Guid reservationId, StockRecheck request, ClaimsPrincipal user,
        InventoryDatabase db, TimeProvider clock, CancellationToken ct) =>
        WithStaffOrder(db, clock, branchId, reservationId, Subject(user), (branch, order, now) =>
        {
            if (order.StockRecheck is not null)
            {
                return Results.NoContent();
            }

            if (!NeedsRecheck(order) || request.ReturnToSale && !Safe(branch, order, now))
            {
                return Conflict("The stock cannot be returned to sale.");
            }

            branch.FinishStock(order.Lines, request.ReturnToSale);
            order.StockRecheck = new VerifiedStockRecheck(Subject(user), now, request.ReturnToSale);
            return Results.NoContent();
        }, ct);

    private static Task<IResult> Scan(Guid branchId, PickupScan request, ClaimsPrincipal user, InventoryDatabase db,
        TimeProvider clock, CancellationToken ct) =>
        WithPickup(db, clock, branchId, Subject(user), request.Token, (_, order, now) =>
        {
            order.FirstVerifiedScanAt ??= now;
            return Results.Ok(StaffView(order));
        }, ct);

    private static Task<IResult> Handover(Guid branchId, ConfirmHandover request, ClaimsPrincipal user, InventoryDatabase db,
        TimeProvider clock, CancellationToken ct) =>
        WithPickup(db, clock, branchId, Subject(user), request.Token, (branch, order, now) =>
        {
            if (!request.GoodsChecked || order.FirstVerifiedScanAt is null)
            {
                return Conflict("Scan the pickup code and check the goods before confirming handover.");
            }

            Collect(branch, order, Subject(user), now, now, reconciled: false);
            return Results.Ok(StaffView(order));
        }, ct);

    private static Task<IResult> Reconcile(Guid branchId, Guid reservationId, ReconcileHandover request, ClaimsPrincipal user,
        InventoryDatabase db, TimeProvider clock, CancellationToken ct) =>
        WithStaffOrder(db, clock, branchId, reservationId, Subject(user), (branch, order, now) =>
        {
            if (order.Handover is { Reconciled: true } previous && previous.At == request.ActualHandoverAt)
            {
                return Results.Ok(StaffView(order));
            }

            if (!request.GoodsHandedOver || order.StockRecheck is not null ||
                order.Status != ReservationStatus.Ready && order.ClosureReason != "MissedPickup" ||
                order.FirstVerifiedScanAt is not { } scan || request.ActualHandoverAt < scan ||
                request.ActualHandoverAt >= order.PickupEnds || request.ActualHandoverAt > now ||
                !Safe(branch, order, request.ActualHandoverAt))
            {
                return Conflict("A matching scan and confirmed handover within the pickup window are required.");
            }

            Collect(branch, order, Subject(user), request.ActualHandoverAt, now, reconciled: true);
            return Results.Ok(StaffView(order));
        }, ct);

    private static void Collect(BranchInventory branch, Reservation order, Guid staffId, DateTimeOffset handoverAt,
        DateTimeOffset recordedAt, bool reconciled)
    {
        branch.FinishStock(order.Lines, resell: false);
        order.ClosureReason = null;
        order.Status = ReservationStatus.Collected;
        order.Handover = new Handover(Guid.NewGuid(), staffId, handoverAt, recordedAt, reconciled);
    }

    private static Task<IResult> WithPickup(InventoryDatabase db, TimeProvider clock, Guid branchId, Guid staffId,
        string token, Func<BranchInventory, Reservation, DateTimeOffset, IResult> action, CancellationToken ct) =>
        WithStaff(db, branchId, staffId, async (branch, store) =>
        {
            if (token?.Length != 64 || await store.FindByToken(branchId, token) is not { } order)
            {
                return Results.NotFound();
            }

            var now = clock.GetUtcNow();
            await store.ApplyDeadline(order, now);
            if (order.Status != ReservationStatus.Ready || now < order.PickupStarts || now >= order.PickupEnds ||
                !Safe(branch, order, now))
            {
                return Results.Problem(statusCode: 409,
                    detail: order.Status == ReservationStatus.Collected
                        ? "This reservation was already collected." : "The reservation is ineligible for pickup.",
                    extensions: new Dictionary<string, object?> { ["pickupStatus"] = order.Status.ToString() });
            }

            var result = action(branch, order, now);
            if (InventoryDatabase.IsSuccess(result))
            {
                await store.Save(order);
            }

            return result;
        }, ct);

    internal static Task<IResult> WithOwner(InventoryDatabase db, TimeProvider clock, Guid branchId, Guid reservationId,
        Guid customerId, Func<Reservation, DateTimeOffset, IResult> action, CancellationToken ct) =>
        db.Change(branchId, async (_, store) =>
        {
            if (await store.Find(branchId, reservationId) is not { } order || order.CustomerId != customerId)
            {
                return Results.NotFound();
            }

            var now = clock.GetUtcNow();
            await store.ApplyDeadline(order, now);
            var result = action(order, now);
            if (InventoryDatabase.IsSuccess(result))
            {
                await store.Save(order);
            }

            return result;
        }, ct);

    private static Task<IResult> WithStaffOrder(InventoryDatabase db, TimeProvider clock, Guid branchId, Guid reservationId,
        Guid staffId, Func<BranchInventory, Reservation, DateTimeOffset, IResult> action, CancellationToken ct) =>
        WithStaff(db, branchId, staffId, async (branch, store) =>
        {
            if (await store.Find(branchId, reservationId) is not { } order)
            {
                return Results.NotFound();
            }

            var now = clock.GetUtcNow();
            await store.ApplyDeadline(order, now);
            var result = action(branch, order, now);
            if (InventoryDatabase.IsSuccess(result))
            {
                await store.Save(order);
            }

            return result;
        }, ct);

    private static Task<IResult> WithStaff(InventoryDatabase db, Guid branchId, Guid staffId,
        Func<BranchInventory, ReservationStore, Task<IResult>> action, CancellationToken ct) =>
        db.Change(branchId, (branch, store) =>
        {
            try
            {
                branch.RequireAssignedStaff(staffId);
            }
            catch (UnauthorizedAccessException)
            {
                return Task.FromResult<IResult>(Results.Forbid());
            }

            return action(branch, store);
        }, ct);

    private static async Task<IResult> SuspendUnsafe(BranchInventory branch, ReservationStore store, UnsafeOffer request,
        Guid actor, DateTimeOffset now)
    {
        if (request.Batch.HasValue == request.BagId.HasValue || string.IsNullOrWhiteSpace(request.Reason) || request.Reason.Length > 250)
        {
            return Results.BadRequest();
        }

        try
        {
            branch.SuspendUnsafeOffer(actor, request.Batch, request.BagId);
        }
        catch (KeyNotFoundException)
        {
            return Results.NotFound();
        }

        var incident = new SafetyIncident(Guid.NewGuid(), request.Reason.Trim(), actor, now);
        await store.SaveIncident(branch.Profile.Id, request, incident);
        var orders = await store.ReadBranch(branch.Profile.Id);
        var affected = 0;
        foreach (var order in orders)
        {
            if (order.Status is not (ReservationStatus.AwaitingPayment or ReservationStatus.Paid or ReservationStatus.Ready) ||
                !order.Lines.Any(line => request.Batch is { } batch
                    ? branch.ContainsBatch(line.Offer, batch) : line.Offer.BagId == request.BagId))
            {
                continue;
            }

            order.CloseAtDeadline(now);
            if (order.Status is ReservationStatus.AwaitingPayment or ReservationStatus.Paid or ReservationStatus.Ready)
            {
                order.SafetyIncident = incident;
                order.Cancel("UnsafeOffer", refundPaid: true);
                affected++;
            }

            await store.Save(order);
        }

        return Results.Ok(new { affected });
    }

    private static bool NeedsRecheck(Reservation order) =>
        order.StockRecheck is null && order.Status is ReservationStatus.Cancelled or ReservationStatus.Expired;

    private static bool Safe(BranchInventory branch, Reservation order, DateTimeOffset now) =>
        order.Lines.All(line => branch.IsSafeAt(line.Offer, TimeZoneInfo.ConvertTime(now, branch.Profile.TimeZone).DateTime));

    private static ReservationPolicy? ReadPolicy(IConfiguration config) =>
        config.GetValue<int>("Reservations:HoldMinutes") is > 0 and <= 1440 and var minutes &&
        config.GetValue<bool?>("Reservations:RefundPaidCancellation") is { } refund
            ? new(minutes, refund) : null;

    private static DateTimeOffset ToUtc(DateTime local, TimeZoneInfo zone)
    {
        if (zone.IsAmbiguousTime(local) || zone.IsInvalidTime(local))
        {
            throw new ArgumentException("The pickup time must be unambiguous in the branch time zone.");
        }

        return TimeZoneInfo.ConvertTimeToUtc(local, zone);
    }

    internal static Guid Subject(ClaimsPrincipal user) => Guid.Parse(user.FindFirst("sub")!.Value);
    private static IResult Conflict(string detail) => Results.Problem(statusCode: 409, detail: detail);

    private static object CustomerView(Reservation order) => new
    {
        order.Id,
        order.BranchId,
        order.Pickup,
        holdUntil = order.PaymentDeadline,
        order.Lines,
        order.Total,
        order.PickupToken,
        status = order.Status.ToString(),
        order.ClosureReason,
        payments = order.Payments.Select(payment => new { payment.Provider, payment.ChargeId, payment.Amount, payment.Currency, status = payment.Status.ToString() }),
        order.Refunds
    };

    private static object StaffView(Reservation order) => new
    {
        order.Id,
        order.Pickup,
        order.Lines,
        status = order.Status.ToString(),
        order.Handover,
        order.ClosureReason,
        order.SafetyIncident,
        order.StockRecheck
    };
}
