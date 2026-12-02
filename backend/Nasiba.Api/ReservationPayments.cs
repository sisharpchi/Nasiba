namespace Nasiba.Api;

internal static class ReservationPayments
{
    // A provider adapter calls this only after authenticating the event and normalizing its currency and amount.
    public static Task<IResult> Apply(InventoryDatabase database, TimeProvider clock, string provider,
        Guid branchId, Guid reservationId, VerifiedProviderEvent confirmation, CancellationToken cancellationToken) =>
        database.Change(branchId, async (_, store) =>
        {
            if (string.IsNullOrWhiteSpace(confirmation.EventId) || confirmation.EventId.Length > 200 ||
                string.IsNullOrWhiteSpace(confirmation.ChargeId) || confirmation.ChargeId.Length > 200 ||
                confirmation.Amount <= 0 || confirmation.Currency?.Length != 3 || !Enum.IsDefined(confirmation.Outcome))
            {
                return Results.BadRequest();
            }

            if (await store.Find(branchId, reservationId) is not { } reservation)
            {
                return Results.NotFound();
            }

            var providerEvent = await store.RegisterProviderKey(provider, "event", confirmation.EventId, reservationId);
            if (providerEvent.ReservationId != reservationId)
            {
                return Results.Conflict();
            }

            if (providerEvent.Added)
            {
                var charge = await store.RegisterProviderKey(provider, "charge", confirmation.ChargeId, reservationId);
                if (charge.ReservationId != reservationId)
                {
                    return Results.Conflict();
                }

                reservation.CloseAtDeadline(clock.GetUtcNow());
                reservation.ApplyPayment(provider, confirmation);
                await store.Save(reservation);
            }

            return Results.NoContent();
        }, cancellationToken);
}
