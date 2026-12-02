using System.Text.Json;
using Npgsql;
using NpgsqlTypes;

namespace Nasiba.Api;

internal sealed class ReservationStore(NpgsqlConnection connection, NpgsqlTransaction transaction, CancellationToken cancellationToken)
{
    public bool DeadlineTransitionRecorded { get; private set; }

    public async Task ApplyDeadline(Reservation reservation, DateTimeOffset now)
    {
        var status = reservation.Status;
        reservation.CloseAtDeadline(now);
        if (reservation.Status != status)
        {
            await Save(reservation);
            DeadlineTransitionRecorded = true;
        }
    }

    public async Task LockRequest(Guid customerId)
    {
        await using var command = new NpgsqlCommand(
            "SELECT pg_advisory_xact_lock(hashtextextended(@key, 0))", connection, transaction);
        command.Parameters.AddWithValue("key", $"reservation:{customerId}");
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public Task<Reservation?> FindRequest(Guid customerId, Guid requestId) =>
        Read("customer_id = @scope AND request_id = @key", customerId, requestId);

    public Task<Reservation?> Find(Guid branchId, Guid reservationId) =>
        Read("branch_id = @scope AND reservation_id = @key", branchId, reservationId);

    public Task<Reservation?> FindByToken(Guid branchId, string token) =>
        Read("branch_id = @scope AND state ->> 'PickupToken' = @key", branchId, token);

    public async Task<List<Reservation>> ReadBranch(Guid branchId)
    {
        await using var command = new NpgsqlCommand(
            "SELECT state FROM reservations WHERE branch_id = @branch", connection, transaction);
        command.Parameters.AddWithValue("branch", branchId);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var reservations = new List<Reservation>();
        while (await reader.ReadAsync(cancellationToken))
        {
            reservations.Add(Decode(reader.GetString(0)));
        }

        return reservations;
    }

    public async Task SaveIncident(Guid branchId, UnsafeOffer offer, SafetyIncident incident)
    {
        await using var command = new NpgsqlCommand("""
            INSERT INTO offer_safety_incidents (incident_id, branch_id, state) VALUES (@id, @branch, @state)
            """, connection, transaction);
        command.Parameters.AddWithValue("id", incident.Id);
        command.Parameters.AddWithValue("branch", branchId);
        command.Parameters.AddWithValue("state", NpgsqlDbType.Jsonb,
            JsonSerializer.Serialize(new { offer.Batch, offer.BagId, Incident = incident }));
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task Save(Reservation reservation)
    {
        await using var command = new NpgsqlCommand("""
            INSERT INTO reservations (reservation_id, branch_id, customer_id, request_id, state)
            VALUES (@id, @branch, @customer, @request, @state)
            ON CONFLICT (reservation_id) DO UPDATE SET state = EXCLUDED.state
            """, connection, transaction);
        command.Parameters.AddWithValue("id", reservation.Id);
        command.Parameters.AddWithValue("branch", reservation.BranchId);
        command.Parameters.AddWithValue("customer", reservation.CustomerId);
        command.Parameters.AddWithValue("request", reservation.RequestId);
        command.Parameters.AddWithValue("state", NpgsqlDbType.Jsonb, JsonSerializer.Serialize(reservation));
        await command.ExecuteNonQueryAsync(cancellationToken);
        await RecordNotificationIntent(reservation);
    }

    private async Task RecordNotificationIntent(Reservation reservation)
    {
        var kind = reservation.Status == ReservationStatus.Ready ? "Ready" :
            reservation.ClosureReason is "UnsafeOffer" or "BranchCannotFulfill" or "BranchUnprepared" ? "BranchCancellation" : null;
        if (kind is null)
        {
            return;
        }

        await using var command = new NpgsqlCommand("""
            INSERT INTO reservation_notification_intents (reservation_id, kind)
            VALUES (@id, @kind) ON CONFLICT DO NOTHING
            """, connection, transaction);
        command.Parameters.AddWithValue("id", reservation.Id);
        command.Parameters.AddWithValue("kind", kind);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task<(Guid ReservationId, bool Added)> RegisterProviderKey(string provider, string kind, string key, Guid reservationId)
    {
        await using var command = new NpgsqlCommand("""
            INSERT INTO reservation_provider_keys (provider, kind, provider_key, reservation_id)
            VALUES (@provider, @kind, @key, @reservation)
            ON CONFLICT DO NOTHING
            """, connection, transaction);
        command.Parameters.AddWithValue("provider", provider);
        command.Parameters.AddWithValue("kind", kind);
        command.Parameters.AddWithValue("key", key);
        command.Parameters.AddWithValue("reservation", reservationId);
        if (await command.ExecuteNonQueryAsync(cancellationToken) == 1)
        {
            return (reservationId, true);
        }

        command.CommandText = """
            SELECT reservation_id FROM reservation_provider_keys
            WHERE provider = @provider AND kind = @kind AND provider_key = @key
            """;
        return ((Guid)(await command.ExecuteScalarAsync(cancellationToken))!, false);
    }

    private async Task<Reservation?> Read(string predicate, Guid scope, object key)
    {
        await using var command = new NpgsqlCommand("SELECT state FROM reservations WHERE " + predicate, connection, transaction);
        command.Parameters.AddWithValue("scope", scope);
        command.Parameters.AddWithValue("key", key);
        return await command.ExecuteScalarAsync(cancellationToken) is string state ? Decode(state) : null;
    }

    private static Reservation Decode(string state) =>
        JsonSerializer.Deserialize<Reservation>(state) ?? throw new InvalidDataException("Missing reservation state.");
}
