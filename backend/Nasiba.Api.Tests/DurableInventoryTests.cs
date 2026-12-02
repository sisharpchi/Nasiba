using System.Diagnostics;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json.Nodes;
using Nasiba.Inventory;
using Npgsql;
using Xunit;

namespace Nasiba.Api.Tests;

public sealed class DurableInventoryTests : IAsyncLifetime
{
    private static readonly Guid Branch = Guid.NewGuid();
    private static readonly Guid AssignedStaff = Guid.NewGuid();
    private static readonly Guid OtherStaff = Guid.NewGuid();
    private static readonly Guid Operator = Guid.NewGuid();
    private static readonly Guid Customer = Guid.NewGuid();
    private static readonly DateOnly PickupDate = new(2030, 12, 2);
    private static readonly BatchKey Batch = new("1234567890123", PickupDate);
    private static readonly OfferDetails Item = new("Kefir", PickupDate, PickupDate.ToDateTime(new TimeOnly(20, 0)), "Milk")
    {
        Category = "Dairy",
        Size = "500 ml"
    };
    private static readonly OfferDetails Bag = new("Bakery bag", PickupDate, PickupDate.ToDateTime(new TimeOnly(21, 0)), "Wheat")
    {
        Category = "Bakery"
    };
    private static readonly string StaffRoute = $"/api/v1/staff/branches/{Branch}";
    private static readonly string OperatorRoute = $"/api/v1/operations/branches/{Branch}";
    private const string PublicRoute = "/api/v1/offers";

    private readonly string databaseName = $"nasiba_test_{Guid.NewGuid():N}";
    private readonly string serverConnection = Environment.GetEnvironmentVariable("NASIBA_TEST_POSTGRES")
        ?? throw new InvalidOperationException("Set NASIBA_TEST_POSTGRES to a disposable PostgreSQL test server.");
    private string databaseConnection = "";

    public async Task InitializeAsync()
    {
        await using var admin = await Open(serverConnection);
        await using var create = new NpgsqlCommand($"CREATE DATABASE {databaseName}", admin);
        await create.ExecuteNonQueryAsync();
        databaseConnection = new NpgsqlConnectionStringBuilder(serverConnection)
        {
            Database = databaseName,
            Pooling = false
        }.ConnectionString;
    }

    public async Task DisposeAsync()
    {
        await using var admin = await Open(serverConnection);
        await using var drop = new NpgsqlCommand($"DROP DATABASE IF EXISTS {databaseName}", admin);
        await drop.ExecuteNonQueryAsync();
    }

    [Fact]
    public async Task CatalogRegistrationIsBranchScopedAndSurvivesRestart()
    {
        const string path = "/catalog/0123456789012";
        var product = new { name = "Kefir", category = "Dairy", size = "500 ml", allergenInformation = "Milk" };
        await using (var api = new ApiFactory(databaseConnection))
        {
            using var staff = api.SignedClient(AssignedStaff, "staff");
            await PublishSchedule(api, staff);
            using var other = api.SignedClient(OtherStaff, "staff");
            using var deniedRead = await other.GetAsync(StaffRoute + path);
            Assert.Equal(HttpStatusCode.Forbidden, deniedRead.StatusCode);
            using var deniedWrite = await other.PutAsJsonAsync(StaffRoute + path, product);
            Assert.Equal(HttpStatusCode.Forbidden, deniedWrite.StatusCode);
            using var missing = await staff.GetAsync(StaffRoute + path);
            Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
            using var created = await staff.PutAsJsonAsync(StaffRoute + path, product);
            Assert.Equal(HttpStatusCode.Created, created.StatusCode);
            using var retry = await staff.PutAsJsonAsync(StaffRoute + path, product);
            Assert.Equal(HttpStatusCode.OK, retry.StatusCode);
            using var conflict = await staff.PutAsJsonAsync(StaffRoute + path, product with { name = "Another product" });
            Assert.Equal(HttpStatusCode.Conflict, conflict.StatusCode);
        }

        await using var restarted = new ApiFactory(databaseConnection);
        using var assigned = restarted.SignedClient(AssignedStaff, "staff");
        var saved = await assigned.GetFromJsonAsync<JsonObject>(StaffRoute + path);
        Assert.Equal("0123456789012", saved!["barcode"]!.GetValue<string>());
        Assert.Equal("Kefir", saved["name"]!.GetValue<string>());
    }

    [StaffWorkflowFact]
    public async Task FlutterStaffWorkflowUsesTheSharedInventoryApi()
    {
        await using var api = new ApiFactory(databaseConnection);
        using var pilot = api.SignedClient(Operator, "operator");
        using var staff = api.SignedClient(AssignedStaff, "staff");
        await CreateWorkflowBranch(pilot, Branch, "Synthetic Branch", AssignedStaff);
        var otherBranch = Guid.NewGuid();
        await CreateWorkflowBranch(pilot, otherBranch, "Other Synthetic Branch", OtherStaff);

        var flutter = new ProcessStartInfo
        {
            FileName = OperatingSystem.IsWindows() ? "cmd.exe" : "flutter",
            WorkingDirectory = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../../mobile")),
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8
        };
        if (OperatingSystem.IsWindows())
        {
            flutter.ArgumentList.Add("/d");
            flutter.ArgumentList.Add("/c");
            flutter.ArgumentList.Add("flutter.bat");
        }

        foreach (var argument in new[] { "test", "--no-pub", "--coverage", "--reporter", "expanded", "test/staff_workflow_test.dart" })
        {
            flutter.ArgumentList.Add(argument);
        }

        var token = staff.DefaultRequestHeaders.Authorization!.Parameter!;
        flutter.Environment["NASIBA_WORKFLOW_API"] = staff.BaseAddress!.ToString();
        flutter.Environment["NASIBA_WORKFLOW_TOKEN"] = token;
        flutter.Environment["NASIBA_WORKFLOW_BRANCH"] = Branch.ToString();
        flutter.Environment["NASIBA_WORKFLOW_OTHER_BRANCH"] = otherBranch.ToString();
        using var process = Process.Start(flutter) ?? throw new InvalidOperationException("Could not start Flutter.");
        var output = process.StandardOutput.ReadToEndAsync();
        var errors = process.StandardError.ReadToEndAsync();
        using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(3));
        try
        {
            await process.WaitForExitAsync(timeout.Token);
        }
        catch (OperationCanceledException)
        {
            process.Kill(entireProcessTree: true);
            throw;
        }

        var result = $"{await output}\n{await errors}".Replace(token, "[fixture token]", StringComparison.Ordinal);
        Assert.True(process.ExitCode == 0, result);
        Assert.Contains("Staff verifies expiry, publishes offers and transfers stock", result);
        Assert.Contains("+2: All tests passed!", result);

        var inventory = await GetInventory(staff);
        Assert.Single(inventory["transfers"]!.AsArray());
    }

    private static async Task CreateWorkflowBranch(HttpClient pilot, Guid id, string name, Guid staff)
    {
        using var response = await pilot.PutAsJsonAsync($"/api/v1/operations/branches/{id}",
            new { name, address = "10 Example Street, Chilonzor", timeZoneId = "Asia/Tashkent", staff = new[] { staff } });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    [Fact]
    public async Task FreshMigrationAndApiRestartPreservePublishedOffers()
    {
        JsonNode? expected;
        Guid bagId;
        var laterBatch = Batch with { ExpiryDate = PickupDate.AddDays(1) };
        await using (var first = new ApiFactory(databaseConnection))
        {
            using var staff = first.SignedClient(AssignedStaff, "staff");
            await PublishSchedule(first, staff);
            using var invalidWindow = await staff.PutAsJsonAsync($"{StaffRoute}/pickup-windows",
                new PickupWindow(PickupDate, new TimeOnly(18, 0), new TimeOnly(23, 0)));
            Assert.Equal(HttpStatusCode.BadRequest, invalidWindow.StatusCode);
            using var invalidBatch = await staff.PostAsJsonAsync($"{StaffRoute}/batches",
                new { batch = Batch, details = Item with { SafeCutoff = PickupDate.ToDateTime(new TimeOnly(19, 0)) }, total = 20, allocated = 3, unitPrice = 5000 });
            Assert.Equal(HttpStatusCode.Conflict, invalidBatch.StatusCode);
            await PublishBatch(staff, Batch, 3);
            await PublishBatch(staff, laterBatch, 1);
            bagId = await PublishBag(staff);
            using var transfer = await staff.PostAsJsonAsync($"{StaffRoute}/transfers", new { batch = Batch, bagId });
            Assert.Equal(HttpStatusCode.NoContent, transfer.StatusCode);

            using var publicClient = first.CreateClient();
            expected = await publicClient.GetFromJsonAsync<JsonNode>(PublicRoute);
        }

        await using var restarted = new ApiFactory(databaseConnection);
        using var discovery = restarted.CreateClient();
        using var restartedStaff = restarted.SignedClient(AssignedStaff, "staff");
        var actual = await discovery.GetFromJsonAsync<JsonNode>(PublicRoute);
        Assert.True(JsonNode.DeepEquals(expected, actual));
        var published = Assert.Single(actual!.AsArray())!;
        Assert.Equal(Branch, published["branch"]!["id"]!.GetValue<Guid>());
        var items = published["items"]!.AsArray();
        Assert.Equal(2, items.Count);
        var item = Assert.Single(items, item => item!["batch"]!["expiryDate"]!.GetValue<string>() == "2030-12-02")!;
        Assert.Equal(2, item["available"]!.GetValue<int>());
        Assert.Equal("2030-12-02", item["pickup"]!["date"]!.GetValue<string>());
        Assert.Equal("18:00:00", item["pickup"]!["start"]!.GetValue<string>());
        Assert.Equal("20:00:00", item["pickup"]!["end"]!.GetValue<string>());
        var bag = Assert.Single(published["bags"]!.AsArray())!;
        Assert.Equal(bagId, bag["id"]!.GetValue<Guid>());
        Assert.Equal(4, bag["available"]!.GetValue<int>());
        Assert.Equal("Wheat, Milk", bag["details"]!["allergenInformation"]!.GetValue<string>());
        var inventory = await GetInventory(restartedStaff);
        Assert.Single(inventory["openingHours"]!.AsArray());
        Assert.Single(inventory["windows"]!.AsArray());
        Assert.Single(inventory["transfers"]!.AsArray());
        Assert.Equal(4, inventory["changes"]!.AsArray().Count);
        await using var connection = await Open(databaseConnection);
        await using var applied = new NpgsqlCommand("SELECT name FROM nasiba_schema_migrations", connection);
        Assert.Equal("001_branch_inventory.sql", await applied.ExecuteScalarAsync());
    }

    [Fact]
    public async Task OnlyAssignedStaffCanReadOrChangeBranchInventory()
    {
        await using var api = new ApiFactory(databaseConnection);
        using var anonymous = api.CreateClient();
        using var staff = api.SignedClient(AssignedStaff, "staff");
        using var outsideBranch = api.SignedClient(OtherStaff, "staff");
        using var customer = api.SignedClient(Customer, "customer");
        using var customerWithMatchingSubject = api.SignedClient(AssignedStaff, "customer");
        using var pilot = api.SignedClient(Operator, "operator");
        using var missingSubject = api.SignedClient(Guid.Empty, "staff");
        using var badToken = api.CreateClient();
        badToken.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", "invalid");
        await PublishSchedule(api, staff);

        var denied = new[]
        {
            (anonymous, HttpStatusCode.Unauthorized), (badToken, HttpStatusCode.Unauthorized),
            (missingSubject, HttpStatusCode.Unauthorized), (customer, HttpStatusCode.Forbidden),
            (customerWithMatchingSubject, HttpStatusCode.Forbidden), (outsideBranch, HttpStatusCode.Forbidden),
            (pilot, HttpStatusCode.Forbidden)
        };
        foreach (var (client, status) in denied)
        {
            using var read = await client.GetAsync($"{StaffRoute}/inventory");
            Assert.Equal(status, read.StatusCode);
            using var change = await client.PutAsJsonAsync($"{StaffRoute}/pickup-windows",
                new PickupWindow(PickupDate, new TimeOnly(17, 0), new TimeOnly(19, 0)));
            Assert.Equal(status, change.StatusCode);
        }

        using var deniedAssignment = await staff.PutAsJsonAsync($"{OperatorRoute}/staff", new { staff = new[] { OtherStaff } });
        Assert.Equal(HttpStatusCode.Forbidden, deniedAssignment.StatusCode);
        await PublishBatch(staff, Batch, 1);
        var inventory = await GetInventory(staff);
        Assert.Equal("18:00:00", inventory["windows"]![0]!["start"]!.GetValue<string>());
        using var assign = await pilot.PutAsJsonAsync($"{OperatorRoute}/staff", new { staff = new[] { OtherStaff } });
        Assert.Equal(HttpStatusCode.NoContent, assign.StatusCode);
        using var formerlyAssigned = await staff.GetAsync($"{StaffRoute}/inventory");
        Assert.Equal(HttpStatusCode.Forbidden, formerlyAssigned.StatusCode);
        Assert.Single((await GetInventory(outsideBranch))["batches"]!.AsArray());
        Assert.Single((await customer.GetFromJsonAsync<JsonArray>(PublicRoute))!);
    }

    [Fact]
    public async Task StaffCanEditAndPauseBothOfferTypesWithAnAuditTrail()
    {
        await using var api = new ApiFactory(databaseConnection);
        using var staff = api.SignedClient(AssignedStaff, "staff");
        using var discovery = api.CreateClient();
        await PublishSchedule(api, staff);
        await PublishBatch(staff, Batch, 3);
        var bagId = await PublishBag(staff);

        using var editBatch = await staff.PutAsJsonAsync($"{StaffRoute}/batches",
            new { batch = Batch, details = Item, total = 20, allocated = 2, unitPrice = 6000 });
        Assert.Equal(HttpStatusCode.NoContent, editBatch.StatusCode);
        using var editBag = await staff.PutAsJsonAsync($"{StaffRoute}/bags/{bagId}",
            new { details = Bag, prepared = 5, unitPrice = 16000 });
        Assert.Equal(HttpStatusCode.NoContent, editBag.StatusCode);
        var offers = Assert.Single((await discovery.GetFromJsonAsync<JsonArray>(PublicRoute))!)!;
        var item = Assert.Single(offers["items"]!.AsArray())!;
        Assert.Equal(2, item["available"]!.GetValue<int>());
        Assert.Equal(6000m, item["unitPrice"]!.GetValue<decimal>());
        var bag = Assert.Single(offers["bags"]!.AsArray())!;
        Assert.Equal(5, bag["available"]!.GetValue<int>());
        Assert.Equal(16000m, bag["unitPrice"]!.GetValue<decimal>());

        using var pauseBatch = await staff.PostAsJsonAsync($"{StaffRoute}/batches/pause", new { batch = Batch });
        Assert.Equal(HttpStatusCode.NoContent, pauseBatch.StatusCode);
        using var pauseBag = await staff.PostAsync($"{StaffRoute}/bags/{bagId}/pause", null);
        Assert.Equal(HttpStatusCode.NoContent, pauseBag.StatusCode);
        Assert.Empty((await discovery.GetFromJsonAsync<JsonArray>(PublicRoute))!);
        var inventory = await GetInventory(staff);
        var changes = inventory["changes"]!.AsArray();
        Assert.Equal(6, changes.Count);
        Assert.All(changes, change => Assert.Equal(AssignedStaff, change!["staffId"]!.GetValue<Guid>()));
        Assert.Equal(2, changes.Count(change => change!["paused"]!.GetValue<bool>()));
    }

    [Fact]
    public async Task TwoApiInstancesRecordExactlyOneTransferOfTheLastUnit()
    {
        await using var first = new ApiFactory(databaseConnection);
        await using var second = new ApiFactory(databaseConnection);
        using var firstStaff = first.SignedClient(AssignedStaff, "staff");
        using var secondStaff = second.SignedClient(AssignedStaff, "staff");
        await PublishSchedule(first, firstStaff);
        await PublishBatch(firstStaff, Batch, 1);
        var firstBag = await PublishBag(firstStaff);
        var secondBag = await PublishBag(secondStaff);
        Assert.NotEqual(firstStaff.BaseAddress, secondStaff.BaseAddress);

        await using var connection = await Open(databaseConnection);
        await using var blocker = await connection.BeginTransactionAsync();
        await using var lockBranch = new NpgsqlCommand("SELECT branch_id FROM branch_inventory FOR UPDATE", connection, blocker);
        await lockBranch.ExecuteScalarAsync();
        var firstClaim = firstStaff.PostAsJsonAsync($"{StaffRoute}/transfers", new { batch = Batch, bagId = firstBag });
        var secondClaim = secondStaff.PostAsJsonAsync($"{StaffRoute}/transfers", new { batch = Batch, bagId = secondBag });

        // Confirm both HTTP requests reached PostgreSQL while the branch row was locked.
        await using var observer = await Open(databaseConnection);
        await using var waiting = new NpgsqlCommand("""
            SELECT count(*) FROM pg_stat_activity
            WHERE datname = current_database() AND wait_event_type = 'Lock' AND query LIKE 'SELECT state%FOR UPDATE'
            """, observer);
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        try
        {
            while ((long)(await waiting.ExecuteScalarAsync(deadline.Token))! < 2)
            {
                await Task.Delay(25, deadline.Token);
            }
        }
        finally
        {
            await blocker.RollbackAsync();
        }

        using var firstResult = await firstClaim;
        using var secondResult = await secondClaim;
        Assert.Equal(new[] { HttpStatusCode.NoContent, HttpStatusCode.Conflict },
            new[] { firstResult.StatusCode, secondResult.StatusCode }.Order());
        var winner = firstResult.StatusCode == HttpStatusCode.NoContent ? firstBag : secondBag;
        var inventory = await GetInventory(secondStaff);
        Assert.Equal(0, inventory["batches"]![0]!["offer"]!["stock"]!["available"]!.GetValue<int>());
        var transfer = Assert.Single(inventory["transfers"]!.AsArray())!;
        Assert.Equal(winner, transfer["bagId"]!.GetValue<Guid>());
        Assert.Equal(1, transfer["quantity"]!.GetValue<int>());
        using var discovery = first.CreateClient();
        var branches = await discovery.GetFromJsonAsync<JsonArray>(PublicRoute);
        Assert.Empty(Assert.Single(branches!)!["items"]!.AsArray());
    }

    private static async Task PublishSchedule(ApiFactory api, HttpClient staff)
    {
        using var pilot = api.SignedClient(Operator, "operator");
        using var branch = await pilot.PutAsJsonAsync(OperatorRoute, new
        {
            name = "Synthetic Branch",
            address = "10 Example Street",
            timeZoneId = "Asia/Tashkent",
            latitude = 41.31m,
            longitude = 69.24m,
            staff = new[] { AssignedStaff }
        });
        Assert.Equal(HttpStatusCode.Created, branch.StatusCode);
        using var hours = await staff.PutAsJsonAsync($"{StaffRoute}/opening-hours",
            new { date = PickupDate, opens = new TimeOnly(9, 0), closes = new TimeOnly(21, 0) });
        Assert.Equal(HttpStatusCode.NoContent, hours.StatusCode);
        using var window = await staff.PutAsJsonAsync($"{StaffRoute}/pickup-windows",
            new PickupWindow(PickupDate, new TimeOnly(18, 0), new TimeOnly(20, 0)));
        Assert.Equal(HttpStatusCode.NoContent, window.StatusCode);
    }

    private static async Task PublishBatch(HttpClient staff, BatchKey batch, int allocated)
    {
        using var published = await staff.PostAsJsonAsync($"{StaffRoute}/batches",
            new { batch, details = Item, total = 20, allocated, unitPrice = 5000 });
        Assert.Equal(HttpStatusCode.Created, published.StatusCode);
    }

    private static async Task<Guid> PublishBag(HttpClient staff)
    {
        using var published = await staff.PostAsJsonAsync($"{StaffRoute}/bags",
            new { details = Bag, prepared = 4, unitPrice = 15000 });
        Assert.Equal(HttpStatusCode.Created, published.StatusCode);
        var body = await published.Content.ReadFromJsonAsync<JsonNode>();
        return body!["id"]!.GetValue<Guid>();
    }

    private static async Task<JsonNode> GetInventory(HttpClient staff) =>
        (await staff.GetFromJsonAsync<JsonNode>($"{StaffRoute}/inventory"))!;

    private static async Task<NpgsqlConnection> Open(string connectionString)
    {
        var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        return connection;
    }
}

[AttributeUsage(AttributeTargets.Method)]
internal sealed class StaffWorkflowFactAttribute : FactAttribute
{
    public StaffWorkflowFactAttribute()
    {
        if (Environment.GetEnvironmentVariable("NASIBA_VERIFY_FLUTTER") != "1")
        {
            Skip = "Set NASIBA_VERIFY_FLUTTER=1 to run the Flutter workflow against the test API.";
        }
    }
}
