using System.Text.Json;
using Nasiba.Inventory;
using Npgsql;
using NpgsqlTypes;

namespace Nasiba.Api;

internal sealed class InventoryDatabase(NpgsqlDataSource dataSource, TimeProvider clock)
{
    private static readonly string[] Migrations = ["001_branch_inventory.sql", "002_reservations.sql", "003_click_shop.sql"];

    public async Task Migrate(CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);

        // Serialize startup migrations across API instances using this database.
        await using var command = new NpgsqlCommand("""
            SELECT pg_advisory_xact_lock(741360623);
            CREATE TABLE IF NOT EXISTS nasiba_schema_migrations (name text PRIMARY KEY);
            """, connection, transaction);
        await command.ExecuteNonQueryAsync(cancellationToken);

        foreach (var migration in Migrations)
        {
            command.Parameters.Clear();
            command.Parameters.AddWithValue("name", migration);
            command.CommandText = "SELECT 1 FROM nasiba_schema_migrations WHERE name = @name";
            if (await command.ExecuteScalarAsync(cancellationToken) is not null)
            {
                continue;
            }

            using var stream = typeof(InventoryDatabase).Assembly.GetManifestResourceStream($"Nasiba.Api.Migrations.{migration}")
                ?? throw new InvalidOperationException($"Migration {migration} is missing.");
            using var reader = new StreamReader(stream);
            command.CommandText = await reader.ReadToEndAsync(cancellationToken);
            await command.ExecuteNonQueryAsync(cancellationToken);
            command.CommandText = "INSERT INTO nasiba_schema_migrations (name) VALUES (@name)";
            await command.ExecuteNonQueryAsync(cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<BranchOffers>> ListOffers(CancellationToken cancellationToken)
    {
        var branches = new List<BranchOffers>();
        await using var command = dataSource.CreateCommand("SELECT state FROM branch_inventory ORDER BY branch_id");
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            var offers = Restore(reader.GetString(0)).ListOffers();
            if (offers.Items.Count > 0 || offers.Bags.Count > 0)
            {
                branches.Add(offers);
            }
        }

        return branches;
    }

    public async Task<bool> Create(BranchInventory branch, CancellationToken cancellationToken)
    {
        var state = branch.Capture();
        await using var command = dataSource.CreateCommand("""
            INSERT INTO branch_inventory (branch_id, state) VALUES (@id, @state)
            ON CONFLICT (branch_id) DO NOTHING
            """);
        BindState(command, state);
        return await command.ExecuteNonQueryAsync(cancellationToken) == 1;
    }

    public async Task<Guid?> FindReservationBranch(Guid reservationId, CancellationToken cancellationToken)
    {
        await using var command = dataSource.CreateCommand("SELECT branch_id FROM reservations WHERE reservation_id = @id");
        command.Parameters.AddWithValue("id", reservationId);
        return await command.ExecuteScalarAsync(cancellationToken) as Guid?;
    }

    public async Task<BranchInventory?> Read(Guid branchId, CancellationToken cancellationToken)
    {
        await using var command = dataSource.CreateCommand("SELECT state FROM branch_inventory WHERE branch_id = @id");
        command.Parameters.AddWithValue("id", branchId);
        return await command.ExecuteScalarAsync(cancellationToken) is string state ? Restore(state) : null;
    }

    public Task<IResult> Change(Guid branchId, Func<BranchInventory, IResult> change, CancellationToken cancellationToken) =>
        Change(branchId, (branch, _) => Task.FromResult(change(branch)), cancellationToken);

    internal async Task<IResult> Change(Guid branchId, Func<BranchInventory, ReservationStore, Task<IResult>> change,
        CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(System.Data.IsolationLevel.ReadCommitted, cancellationToken);
        await using var read = new NpgsqlCommand(
            "SELECT state FROM branch_inventory WHERE branch_id = @id FOR UPDATE", connection, transaction);
        read.Parameters.AddWithValue("id", branchId);
        if (await read.ExecuteScalarAsync(cancellationToken) is not string state)
        {
            return Results.NotFound();
        }

        var branch = Restore(state);
        var store = new ReservationStore(connection, transaction, cancellationToken);
        var result = await change(branch, store);
        if (!IsSuccess(result))
        {
            if (store.DeadlineTransitionRecorded)
            {
                await transaction.CommitAsync(cancellationToken);
            }

            return result;
        }

        await using var update = new NpgsqlCommand(
            "UPDATE branch_inventory SET state = @state WHERE branch_id = @id", connection, transaction);
        BindState(update, branch.Capture());
        await update.ExecuteNonQueryAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return result;
    }

    internal static bool IsSuccess(IResult result) => result is IStatusCodeHttpResult { StatusCode: >= 200 and < 300 };

    private BranchInventory Restore(string json) => BranchInventory.Restore(
        JsonSerializer.Deserialize<BranchSnapshot>(json) ?? throw new InvalidDataException("Missing branch state."), clock);

    private static void BindState(NpgsqlCommand command, BranchSnapshot state)
    {
        command.Parameters.AddWithValue("id", state.BranchId);
        command.Parameters.AddWithValue("state", NpgsqlDbType.Jsonb, JsonSerializer.Serialize(state));
    }
}
