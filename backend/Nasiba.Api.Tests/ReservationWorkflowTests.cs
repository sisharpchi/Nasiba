using System.Net;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.WebUtilities;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using Npgsql;
using Xunit;

namespace Nasiba.Api.Tests;

public sealed class ReservationWorkflowTests : IAsyncLifetime
{
    private static readonly Guid Branch = Guid.NewGuid();
    private static readonly Guid OtherBranch = Guid.NewGuid();
    private static readonly Guid Staff = Guid.NewGuid();
    private static readonly Guid SecondStaff = Guid.NewGuid();
    private static readonly Guid OtherStaff = Guid.NewGuid();
    private static readonly Guid Customer = Guid.NewGuid();
    private static readonly Guid OtherCustomer = Guid.NewGuid();
    private static readonly Guid Provider = Guid.NewGuid();
    private const string PickupDate = "2030-12-02";
    private const string NextDate = "2030-12-03";
    private readonly string databaseName = $"nasiba_reservation_test_{Guid.NewGuid():N}";
    private readonly WorkflowClock clock = new();
    private readonly string serverConnection = Environment.GetEnvironmentVariable("NASIBA_TEST_POSTGRES")
        ?? throw new InvalidOperationException("Set NASIBA_TEST_POSTGRES to a disposable PostgreSQL test server.");
    private string databaseConnection = "";

    public async Task InitializeAsync()
    {
        await DatabaseCommand($"CREATE DATABASE {databaseName}");
        databaseConnection = new NpgsqlConnectionStringBuilder(serverConnection) { Database = databaseName, Pooling = false }.ConnectionString;
    }

    public Task DisposeAsync() => DatabaseCommand($"DROP DATABASE IF EXISTS {databaseName}");

    [Fact]
    public async Task MixedReservationRejectsInvalidSelectionsWithoutStockLossAndReplaysAfterRestart()
    {
        Guid bag;
        Guid tomorrowBag;
        Guid otherBranchBag;
        var requestId = Guid.NewGuid();
        string orderId;
        await using (var api = NewApi())
        {
            bag = await Seed(api, individual: 2, bags: 1);
            tomorrowBag = await PublishBag(api, Branch, Staff, NextDate, 1);
            otherBranchBag = await Seed(api, individual: 1, bags: 1, branchId: OtherBranch);
            using var customer = api.SignedClient(Customer, "customer");
            using var staff = api.SignedClient(Staff, "staff");

            await Post(customer, CustomerRoute(Branch), new { requestId, lines = new[] { Item(), Bag(bag, 2) } }, HttpStatusCode.Conflict);
            await Post(customer, CustomerRoute(Branch), new { requestId, lines = new[] { Item(), Bag(tomorrowBag) } }, HttpStatusCode.Conflict);
            await Post(customer, CustomerRoute(Branch), new { requestId, lines = new[] { Item(), Bag(otherBranchBag, branchId: OtherBranch) } }, HttpStatusCode.BadRequest);
            Assert.Equal(2, await ItemAvailability(staff));

            var order = await Create(customer, requestId, Item(), Bag(bag));
            orderId = Value(order, "id");
            Assert.Equal("AwaitingPayment", Value(order, "status"));
            Assert.Equal(20000m, order["total"]!.GetValue<decimal>());
            Assert.Equal(PickupDate, Value(order["pickup"]!, "date"));
            Assert.Equal("18:00:00", Value(order["pickup"]!, "start"));
            Assert.Equal(2, order["lines"]!.AsArray().Count);
            Assert.Equal(1, await ItemAvailability(staff));
            var inventory = await Get(staff, StaffRoute(Branch) + "/inventory");
            var heldBag = Assert.Single(inventory["bags"]!.AsArray(), entry => Value(entry!, "id") == bag.ToString());
            Assert.Equal(0, heldBag!["offer"]!["stock"]!["available"]!.GetValue<int>());
        }

        await using var restarted = NewApi();
        using var restartedCustomer = restarted.SignedClient(Customer, "customer");
        using var restartedStaff = restarted.SignedClient(Staff, "staff");
        var replay = await Post(restartedCustomer, CustomerRoute(Branch), new { requestId, lines = new[] { Bag(bag), Item() } }, HttpStatusCode.OK);
        Assert.Equal(orderId, Value(replay!, "id"));
        await Post(restartedCustomer, CustomerRoute(Branch), new { requestId, lines = new[] { Item() } }, HttpStatusCode.Conflict);
        Assert.Equal(1, await ItemAvailability(restartedStaff));
    }

    [Fact]
    public async Task TwoApiInstancesCreateOnlyOneReservationForTheLastUnit()
    {
        await using var first = NewApi();
        await using var second = NewApi();
        await Seed(first, individual: 1, bags: 1);
        using var firstCustomer = first.SignedClient(Customer, "customer");
        using var secondCustomer = second.SignedClient(OtherCustomer, "customer");
        using var staff = second.SignedClient(Staff, "staff");
        var requests = await RaceBranchRequests(
            () => firstCustomer.PostAsJsonAsync(CustomerRoute(Branch), new { requestId = Guid.NewGuid(), lines = new[] { Item() } }),
            () => secondCustomer.PostAsJsonAsync(CustomerRoute(Branch), new { requestId = Guid.NewGuid(), lines = new[] { Item() } }));
        using var firstResult = requests[0];
        using var secondResult = requests[1];
        Assert.Single(requests, response => response.StatusCode == HttpStatusCode.Created);
        Assert.Single(requests, response => response.StatusCode == HttpStatusCode.Conflict);
        Assert.Equal(0, await ItemAvailability(staff));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task CancelledOrExpiredStockWaitsForStaffRecheck(bool expire)
    {
        await using var api = NewApi();
        var bag = await Seed(api, individual: 1, bags: 1);
        using var customer = api.SignedClient(Customer, "customer");
        using var staff = api.SignedClient(Staff, "staff");
        var order = await Create(customer, Guid.NewGuid(), Item(), Bag(bag));
        var id = Value(order, "id");
        if (expire)
        {
            clock.Now = clock.Now.AddMinutes(10);
            Assert.Equal("Expired", Value(await Get(customer, CustomerRoute(Branch, id)), "status"));
        }
        else
        {
            await Post(customer, CustomerRoute(Branch, id) + "/cancellation", new { }, HttpStatusCode.OK);
        }

        Assert.Equal(0, await ItemAvailability(staff));
        Assert.Empty((await Get(customer, "/api/v1/offers")).AsArray());
        var stockRecheck = StaffRoute(Branch) + $"/reservations/{id}/stock-recheck";
        await Post(staff, stockRecheck, new { }, HttpStatusCode.BadRequest);
        Assert.Equal(0, await ItemAvailability(staff));
        await Post(staff, stockRecheck, new { returnToSale = true }, HttpStatusCode.NoContent);
        await Post(staff, stockRecheck, new { returnToSale = true }, HttpStatusCode.NoContent);
        Assert.Equal(1, await ItemAvailability(staff));
        var offers = Assert.Single((await Get(customer, "/api/v1/offers")).AsArray());
        Assert.Equal(1, Assert.Single(offers!["bags"]!.AsArray())!["available"]!.GetValue<int>());
    }

    [Fact]
    public async Task ProviderEventsKeepOnePaymentPerChargeAndRefundLateAndDistinctExtraCharges()
    {
        string paidId;
        string expiringId;
        await using (var api = NewApi())
        {
            await Seed(api, individual: 2, bags: 1);
            using var customer = api.SignedClient(Customer, "customer");
            using var provider = api.SignedClient(Provider, "test-payment-provider");
            paidId = Value(await Create(customer, Guid.NewGuid(), Item()), "id");
            expiringId = Value(await Create(customer, Guid.NewGuid(), Item()), "id");

            await Payment(provider, paidId, "attempt-pending", "attempt", outcome: 0);
            var pending = await Get(customer, CustomerRoute(Branch, paidId));
            Assert.Equal("AwaitingPayment", Value(pending, "status"));
            AssertPayment(pending, "attempt", "Pending");

            await Payment(provider, paidId, "attempt-failed", "attempt", outcome: 1);
            var failed = await Get(customer, CustomerRoute(Branch, paidId));
            Assert.Equal("AwaitingPayment", Value(failed, "status"));
            AssertPayment(failed, "attempt", "Failed");

            await Payment(provider, paidId, "wrong-amount", "mismatch", amount: 4900);
            var mismatch = await Get(customer, CustomerRoute(Branch, paidId));
            Assert.Equal("AwaitingPayment", Value(mismatch, "status"));
            AssertPayment(mismatch, "mismatch", "Reconciliation");

            await Payment(provider, paidId, "accepted", "first-charge");
            var paid = await Get(customer, CustomerRoute(Branch, paidId));
            Assert.Equal("Paid", Value(paid, "status"));
            AssertPayment(paid, "first-charge", "Accepted");
            Assert.Empty(paid["refunds"]!.AsArray());
        }

        await using var restarted = NewApi();
        using var restartedCustomer = restarted.SignedClient(Customer, "customer");
        using var restartedProvider = restarted.SignedClient(Provider, "test-payment-provider");
        await Payment(restartedProvider, paidId, "accepted", "first-charge");
        await Payment(restartedProvider, paidId, "repeat-confirmation", "first-charge");
        var replay = await Get(restartedCustomer, CustomerRoute(Branch, paidId));
        Assert.Equal(3, replay["payments"]!.AsArray().Count);
        Assert.Empty(replay["refunds"]!.AsArray());

        await Payment(restartedProvider, paidId, "second", "second-charge");
        var duplicate = await Get(restartedCustomer, CustomerRoute(Branch, paidId));
        Assert.Equal("Paid", Value(duplicate, "status"));
        AssertPayment(duplicate, "first-charge", "Accepted");
        AssertPayment(duplicate, "second-charge", "RefundRequired");
        AssertRefund(duplicate, "second-charge", "AdditionalCharge");

        clock.Now = clock.Now.AddMinutes(10);
        await Payment(restartedProvider, expiringId, "late", "late-charge");
        var expired = await Get(restartedCustomer, CustomerRoute(Branch, expiringId));
        Assert.Equal("Expired", Value(expired, "status"));
        AssertPayment(expired, "late-charge", "RefundRequired");
        AssertRefund(expired, "late-charge", "InactiveReservation");

        await using var refundHost = NewApi();
        using var refundClient = refundHost.SignedClient(Customer, "customer");
        using var retryProvider = refundHost.SignedClient(Provider, "test-payment-provider");
        await Payment(retryProvider, expiringId, "late", "late-charge");
        var persisted = await Get(refundClient, CustomerRoute(Branch, expiringId));
        Assert.Equal(expired["refunds"]!.ToJsonString(), persisted["refunds"]!.ToJsonString());
    }

    [Fact]
    public async Task OwnershipCancellationCutoffAndRefundReplayUseServerState()
    {
        await using var api = NewApi();
        await Seed(api, individual: 2, bags: 1);
        using var customer = api.SignedClient(Customer, "customer");
        using var intruder = api.SignedClient(OtherCustomer, "customer");
        using var provider = api.SignedClient(Provider, "test-payment-provider");
        var id = Value(await Create(customer, Guid.NewGuid(), Item()), "id");
        var cutoffId = Value(await Create(customer, Guid.NewGuid(), Item()), "id");
        var path = CustomerRoute(Branch, id);

        foreach (var target in new[] { path, path + "/qr", path + "/cancellation" })
        {
            using var denied = await intruder.GetAsync(target);
            Assert.Equal(HttpStatusCode.NotFound, denied.StatusCode);
        }

        await Post(intruder, path + "/cancellation", new { }, HttpStatusCode.NotFound);
        Assert.Equal("AwaitingPayment", Value(await Get(customer, path), "status"));
        await Payment(provider, id, "cancel-payment", "cancel-charge");
        await Payment(provider, cutoffId, "cutoff-payment", "cutoff-charge");
        using var staff = api.SignedClient(Staff, "staff");
        await Post(staff, StaffRoute(Branch) + $"/reservations/{cutoffId}/ready", new { }, HttpStatusCode.OK);
        var eligible = await Get(customer, path + "/cancellation");
        Assert.True(eligible["eligible"]!.GetValue<bool>());
        Assert.Equal(5000m, eligible["refundAmount"]!.GetValue<decimal>());
        var cancelled = await Post(customer, path + "/cancellation", new { }, HttpStatusCode.OK);
        var replay = await Post(customer, path + "/cancellation", new { }, HttpStatusCode.OK);
        Assert.Equal("Cancelled", Value(replay!, "status"));
        AssertRefund(replay!, "cancel-charge", "CustomerCancelled");
        Assert.Equal(cancelled!["refunds"]!.ToJsonString(), replay!["refunds"]!.ToJsonString());

        var cutoffPath = CustomerRoute(Branch, cutoffId) + "/cancellation";
        Assert.True((await Get(customer, cutoffPath))["eligible"]!.GetValue<bool>());
        clock.Now = WorkflowClock.Start;
        await Post(customer, cutoffPath, new { }, HttpStatusCode.Conflict);
        var unchanged = await Get(customer, CustomerRoute(Branch, cutoffId));
        Assert.Equal("Ready", Value(unchanged, "status"));
        Assert.Empty(unchanged["refunds"]!.AsArray());
    }

    [Fact]
    public async Task PickupReusesQrEnforcesBoundariesAndRecordsOneHandoverAcrossApiInstances()
    {
        await using var api = NewApi();
        var bag = await Seed(api, individual: 1, bags: 1);
        await Seed(api, individual: 1, bags: 1, branchId: OtherBranch);
        using var customer = api.SignedClient(Customer, "customer");
        using var staff = api.SignedClient(Staff, "staff");
        using var otherStaff = api.SignedClient(OtherStaff, "staff");
        using var provider = api.SignedClient(Provider, "test-payment-provider");
        var id = Value(await Create(customer, Guid.NewGuid(), Item()), "id");
        var customerQr = CustomerRoute(Branch, id) + "/qr";
        var before = await Get(customer, customerQr);
        Assert.Equal("AwaitingPayment", Value(before, "status"));
        var token = Value(before, "token");
        var scan = StaffRoute(Branch) + "/pickup/scan";

        await Post(staff, scan, new { token }, HttpStatusCode.Conflict);
        await Payment(provider, id, "paid", "charge");
        await Post(staff, scan, new { token }, HttpStatusCode.Conflict);
        await Put(staff, StaffRoute(Branch) + "/pickup-windows",
            new { date = PickupDate, start = "19:00:00", end = "20:00:00" }, HttpStatusCode.NoContent);
        await Post(staff, StaffRoute(Branch) + $"/reservations/{id}/ready", new { }, HttpStatusCode.OK);
        var order = await Get(customer, CustomerRoute(Branch, id));
        Assert.Equal("18:00:00", Value(order["pickup"]!, "start"));
        var ready = await Get(customer, customerQr);
        Assert.Equal("Ready", Value(ready, "status"));
        Assert.Equal(token, Value(ready, "token"));

        await Post(otherStaff, scan, new { token }, HttpStatusCode.Forbidden);
        await Post(otherStaff, StaffRoute(OtherBranch) + "/pickup/scan", new { token }, HttpStatusCode.NotFound);
        var endOrder = await Create(customer, Guid.NewGuid(), Bag(bag));
        var endId = Value(endOrder, "id");
        await Payment(provider, endId, "end-payment", "end-charge", amount: 15000);
        await Post(staff, StaffRoute(Branch) + $"/reservations/{endId}/ready", new { }, HttpStatusCode.OK);
        clock.Now = WorkflowClock.Start.AddDays(-1);
        await Post(staff, scan, new { token }, HttpStatusCode.Conflict);
        clock.Now = WorkflowClock.Start.AddSeconds(-1);
        await Post(staff, scan, new { token }, HttpStatusCode.Conflict);
        clock.Now = WorkflowClock.Start;
        await Post(staff, scan, new { token }, HttpStatusCode.OK);
        var handover = StaffRoute(Branch) + "/pickup/handover";
        await Post(staff, handover, new { token, goodsChecked = false }, HttpStatusCode.Conflict);

        await using (var second = NewApi())
        {
            using var secondStaff = second.SignedClient(SecondStaff, "staff");
            var requests = await RaceBranchRequests(() => staff.PostAsJsonAsync(handover, new { token, goodsChecked = true }),
                () => secondStaff.PostAsJsonAsync(handover, new { token, goodsChecked = true }));
            using var firstResult = requests[0];
            using var secondResult = requests[1];
            Assert.Single(requests, response => response.StatusCode == HttpStatusCode.OK);
            Assert.Single(requests, response => response.StatusCode == HttpStatusCode.Conflict);
            var collected = await Assert.Single(requests, response => response.IsSuccessStatusCode).Content.ReadFromJsonAsync<JsonObject>();
            Assert.NotEqual(Guid.Empty, collected!["handover"]!["id"]!.GetValue<Guid>());
        }

        await using var restarted = NewApi();
        using var restartedStaff = restarted.SignedClient(Staff, "staff");
        using var restartedCustomer = restarted.SignedClient(Customer, "customer");
        using var repeatedScan = await restartedStaff.PostAsJsonAsync(scan, new { token });
        Assert.Equal(HttpStatusCode.Conflict, repeatedScan.StatusCode);
        var problem = await repeatedScan.Content.ReadFromJsonAsync<JsonNode>();
        Assert.NotNull(problem);
        Assert.Equal("Collected", Value(problem, "pickupStatus"));
        await Post(restartedStaff, handover, new { token, goodsChecked = true }, HttpStatusCode.Conflict);
        var final = await Get(restartedCustomer, CustomerRoute(Branch, id));
        Assert.Equal("Collected", Value(final, "status"));
        Assert.Single(final["payments"]!.AsArray());
        Assert.Empty(final["refunds"]!.AsArray());
        clock.Now = WorkflowClock.Start.AddHours(2);
        await Post(restartedStaff, scan, new { token = Value(endOrder, "pickupToken") }, HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task UnsafeIngredientCancelsTheWholePaidReservationAndRecordsItsRefundAndReason()
    {
        await using var api = NewApi();
        var bag = await Seed(api, individual: 2, bags: 2);
        using var customer = api.SignedClient(Customer, "customer");
        using var staff = api.SignedClient(Staff, "staff");
        using var outsider = api.SignedClient(OtherStaff, "staff");
        using var provider = api.SignedClient(Provider, "test-payment-provider");
        var batch = new { barcode = "0123456789012", expiryDate = PickupDate };
        await Post(staff, StaffRoute(Branch) + "/transfers", new { batch, bagId = bag }, HttpStatusCode.NoContent);
        var id = Value(await Create(customer, Guid.NewGuid(), Item(), Bag(bag)), "id");
        await Payment(provider, id, "paid", "charge", amount: 20000);
        await Post(staff, StaffRoute(Branch) + $"/reservations/{id}/ready", new { }, HttpStatusCode.OK);
        var incident = new { batch, reason = "Damaged synthetic packaging" };
        await Post(outsider, StaffRoute(Branch) + "/unsafe-offer", incident, HttpStatusCode.Forbidden);
        var suspended = await Post(staff, StaffRoute(Branch) + "/unsafe-offer", incident, HttpStatusCode.OK);
        Assert.Equal(1, suspended!["affected"]!.GetValue<int>());
        Assert.Empty((await Get(customer, "/api/v1/offers")).AsArray());
        var cancelled = await Get(customer, CustomerRoute(Branch, id));
        Assert.Equal("Cancelled", Value(cancelled, "status"));
        Assert.Equal("UnsafeOffer", Value(cancelled, "closureReason"));
        AssertRefund(cancelled, "charge", "UnsafeOffer", 20000);
        var queued = Assert.Single((await Get(staff, StaffRoute(Branch) + "/reservations")).AsArray());
        Assert.Equal(incident.reason, Value(queued!["safetyIncident"]!, "reason"));
        var notificationsPath = CustomerRoute(Branch, id) + "/notifications";
        using var otherCustomer = api.SignedClient(OtherCustomer, "customer");
        using var denied = await otherCustomer.GetAsync(notificationsPath);
        Assert.Equal(HttpStatusCode.NotFound, denied.StatusCode);
        var notifications = (await Get(customer, notificationsPath)).AsArray();
        Assert.Equal(new[] { "BranchCancellation", "Ready" }, notifications.Select(item => item!.GetValue<string>()));
        await using var connection = new NpgsqlConnection(databaseConnection);
        await connection.OpenAsync();
        await using var intents = new NpgsqlCommand("""
            SELECT kind FROM reservation_notification_intents WHERE reservation_id = @id ORDER BY kind
            """, connection);
        intents.Parameters.AddWithValue("id", Guid.Parse(id));
        await using var reader = await intents.ExecuteReaderAsync();
        var kinds = new List<string>();
        while (await reader.ReadAsync())
        {
            kinds.Add(reader.GetString(0));
        }
        Assert.Equal(new[] { "BranchCancellation", "Ready" }, kinds);
    }

    [Fact]
    public async Task PreparationStartAndPickupEndSeparateUnpreparedBranchFailureFromReadyNoShow()
    {
        await using var api = NewApi();
        await Seed(api, individual: 2, bags: 1);
        using var customer = api.SignedClient(Customer, "customer");
        using var staff = api.SignedClient(Staff, "staff");
        using var provider = api.SignedClient(Provider, "test-payment-provider");
        var noShow = Value(await Create(customer, Guid.NewGuid(), Item()), "id");
        var unprepared = Value(await Create(customer, Guid.NewGuid(), Item()), "id");
        await Payment(provider, noShow, "paid-ready", "ready-charge");
        await Payment(provider, unprepared, "paid-unprepared", "unprepared-charge");
        await Post(staff, StaffRoute(Branch) + $"/reservations/{noShow}/ready", new { }, HttpStatusCode.OK);

        clock.Now = WorkflowClock.Start;
        await Post(staff, StaffRoute(Branch) + $"/reservations/{unprepared}/ready", new { }, HttpStatusCode.Conflict);
        await using (var connection = new NpgsqlConnection(databaseConnection))
        {
            await connection.OpenAsync();
            await using var intent = new NpgsqlCommand("""
                SELECT kind FROM reservation_notification_intents WHERE reservation_id = @id
                """, connection);
            intent.Parameters.AddWithValue("id", Guid.Parse(unprepared));
            Assert.Equal("BranchCancellation", await intent.ExecuteScalarAsync());
        }

        Assert.Equal("Ready", Value(await Get(customer, CustomerRoute(Branch, noShow)), "status"));
        clock.Now = WorkflowClock.Start.AddHours(2);
        var queue = (await Get(staff, StaffRoute(Branch) + "/reservations")).AsArray();
        Assert.Equal(2, queue.Count);
        var missed = await Get(customer, CustomerRoute(Branch, noShow));
        Assert.Equal("Expired", Value(missed, "status"));
        Assert.Equal("MissedPickup", Value(missed, "closureReason"));
        Assert.Empty(missed["refunds"]!.AsArray());
        var failure = await Get(customer, CustomerRoute(Branch, unprepared));
        Assert.Equal("Cancelled", Value(failure, "status"));
        AssertRefund(failure, "unprepared-charge", "BranchUnprepared");
    }

    [Fact]
    public async Task AssignedShiftLeadReconcilesOneHandoverAfterConnectivityLoss()
    {
        string id;
        DateTimeOffset actualHandoverAt;
        await using (var api = NewApi())
        {
            await Seed(api, individual: 1, bags: 1);
            using var customer = api.SignedClient(Customer, "customer");
            using var provider = api.SignedClient(Provider, "test-payment-provider");
            using var staff = api.SignedClient(Staff, "staff");
            var order = await Create(customer, Guid.NewGuid(), Item());
            id = Value(order, "id");
            await Payment(provider, id, "paid", "charge");
            await Post(staff, StaffRoute(Branch) + $"/reservations/{id}/ready", new { }, HttpStatusCode.OK);

            clock.Now = WorkflowClock.Start;
            var token = Value(order, "pickupToken");
            await Post(staff, StaffRoute(Branch) + "/pickup/scan", new { token }, HttpStatusCode.OK);
            actualHandoverAt = clock.Now.AddMinutes(5);
        }

        clock.Now = WorkflowClock.Start.AddHours(2);
        await using var restarted = NewApi();
        using var restartedCustomer = restarted.SignedClient(Customer, "customer");
        using var lead = restarted.SignedClient(SecondStaff, "staff", "shift-lead");
        using var ordinaryStaff = restarted.SignedClient(Staff, "staff");
        var path = StaffRoute(Branch) + $"/reservations/{id}/reconcile-handover";
        Assert.Equal("MissedPickup", Value(await Get(restartedCustomer, CustomerRoute(Branch, id)), "closureReason"));
        var report = new { actualHandoverAt, goodsHandedOver = true };
        await Post(ordinaryStaff, path, report, HttpStatusCode.Forbidden);
        await Post(lead, path, report with { actualHandoverAt = clock.Now }, HttpStatusCode.Conflict);
        var collected = await Post(lead, path, report, HttpStatusCode.OK);
        var replay = await Post(lead, path, report, HttpStatusCode.OK);
        Assert.Equal("Collected", Value(replay!, "status"));
        Assert.Equal(Value(collected!["handover"]!, "id"), Value(replay!["handover"]!, "id"));
        Assert.Equal(actualHandoverAt, replay!["handover"]!["at"]!.GetValue<DateTimeOffset>());
        Assert.True(replay!["handover"]!["reconciled"]!.GetValue<bool>());
        Assert.Single((await Get(restartedCustomer, CustomerRoute(Branch, id)))["payments"]!.AsArray());
    }

    [Fact]
    public async Task ClickCheckoutAndCallbacksAreBoundToTheReservationAndReplayAfterRestart()
    {
        string orderId;
        string lateId;
        long prepared;
        long extra;
        long late;
        await using (var api = new ApiFactory(databaseConnection, clock, click: true))
        {
            await Seed(api, individual: 2, bags: 1);
            using var customer = api.SignedClient(Customer, "customer");
            using var outsider = api.SignedClient(OtherCustomer, "customer");
            using var click = api.CreateClient();
            orderId = Value(await Create(customer, Guid.NewGuid(), Item()), "id");
            lateId = Value(await Create(customer, Guid.NewGuid(), Item()), "id");
            var route = CustomerRoute(Branch, orderId) + "/click-checkout";
            using var forbidden = await outsider.GetAsync(route);
            Assert.Equal(HttpStatusCode.NotFound, forbidden.StatusCode);
            var checkout = new Uri(Value(await Get(customer, route), "url"));
            Assert.Equal("https://my.click.uz/services/pay", checkout.GetLeftPart(UriPartial.Path));
            var fields = QueryHelpers.ParseQuery(checkout.Query);
            Assert.Equal(Guid.Parse(orderId).ToString("N"), fields["transaction_param"].ToString());
            Assert.Equal("5000.00", fields["amount"].ToString());

            Assert.Equal(-1, ClickError(await ClickCallback(click, orderId, 101, invalidSignature: true)));
            Assert.Equal(-2, ClickError(await ClickCallback(click, orderId, 101, amount: "4900")));
            var failed = PrepareId(await ClickCallback(click, orderId, 101));
            AssertPayment(await Get(customer, CustomerRoute(Branch, orderId)), "1234:101", "Pending");
            Assert.Equal(-9, ClickError(await ClickCallback(click, orderId, 101, failed, error: -1)));
            AssertPayment(await Get(customer, CustomerRoute(Branch, orderId)), "1234:101", "Failed");

            prepared = PrepareId(await ClickCallback(click, orderId, 102));
            Assert.Equal(prepared, PrepareId(await ClickCallback(click, orderId, 102)));
            Assert.Equal(-6, ClickError(await ClickCallback(click, lateId, 102, prepared)));
            extra = PrepareId(await ClickCallback(click, orderId, 103));
            late = PrepareId(await ClickCallback(click, lateId, 104));
        }

        await using var restarted = new ApiFactory(databaseConnection, clock, click: true);
        using var provider = restarted.CreateClient();
        using var owner = restarted.SignedClient(Customer, "customer");
        Assert.Equal(0, ClickError(await ClickCallback(provider, orderId, 102, prepared)));
        Assert.Equal(0, ClickError(await ClickCallback(provider, orderId, 102, prepared)));
        Assert.Equal(0, ClickError(await ClickCallback(provider, orderId, 103, extra)));
        var order = await Get(owner, CustomerRoute(Branch, orderId));
        Assert.Equal("Paid", Value(order, "status"));
        Assert.Equal(3, order["payments"]!.AsArray().Count);
        AssertPayment(order, "1234:102", "Accepted");
        AssertRefund(order, "1234:103", "AdditionalCharge");

        clock.Now = clock.Now.AddMinutes(10);
        Assert.Equal(-9, ClickError(await ClickCallback(provider, lateId, 104)));
        Assert.Equal(0, ClickError(await ClickCallback(provider, lateId, 104, late)));
        Assert.Equal(-9, ClickError(await ClickCallback(provider, lateId, 105)));
        var expired = await Get(owner, CustomerRoute(Branch, lateId));
        Assert.Equal("Expired", Value(expired, "status"));
        AssertRefund(expired, "1234:104", "InactiveReservation");

        await using var production = new ApiFactory(databaseConnection, click: true);
        using var productionClient = production.CreateClient();
        using var response = await productionClient.PostAsync("/api/v1/payments/click/prepare", null);
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task HoldStopsAtTheStartOfThePickupWindow()
    {
        await using var api = NewApi();
        await Seed(api, individual: 2, bags: 1);
        using var customer = api.SignedClient(Customer, "customer");
        clock.Now = WorkflowClock.Start.AddMinutes(-5);
        var order = await Create(customer, Guid.NewGuid(), Item());
        Assert.Equal(WorkflowClock.Start, order["holdUntil"]!.GetValue<DateTimeOffset>());
        clock.Now = WorkflowClock.Start;
        Assert.Equal("Expired", Value(await Get(customer, CustomerRoute(Branch, Value(order, "id"))), "status"));
        await Post(customer, CustomerRoute(Branch), new { requestId = Guid.NewGuid(), lines = new[] { Item() } }, HttpStatusCode.Conflict);
    }

    private static async Task<JsonObject> ClickCallback(HttpClient client, string id, long transaction,
        long? prepareId = null, int error = 0, string amount = "5000.00", bool invalidSignature = false)
    {
        const string signedAt = "2030-12-02 17:00:00";
        var reference = Guid.Parse(id).ToString("N");
        var action = prepareId.HasValue ? "1" : "0";
        var providerId = transaction.ToString(CultureInfo.InvariantCulture);
        var preparation = prepareId?.ToString(CultureInfo.InvariantCulture) ?? "";
        var payload = providerId + "1234synthetic-click-key" + reference + preparation + amount + action + signedAt;
        var fields = new Dictionary<string, string>
        {
            ["click_trans_id"] = providerId,
            ["service_id"] = "1234",
            ["click_paydoc_id"] = providerId,
            ["merchant_trans_id"] = reference,
            ["amount"] = amount,
            ["action"] = action,
            ["error"] = error.ToString(CultureInfo.InvariantCulture),
            ["sign_time"] = signedAt,
            ["sign_string"] = invalidSignature ? new string('0', 32) : Convert.ToHexString(MD5.HashData(Encoding.UTF8.GetBytes(payload)))
        };
        if (prepareId.HasValue)
        {
            fields["merchant_prepare_id"] = preparation;
        }

        using var form = new FormUrlEncodedContent(fields);
        using var response = await client.PostAsync("/api/v1/payments/click/" + (prepareId.HasValue ? "complete" : "prepare"), form);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<JsonObject>())!;
    }

    private static int ClickError(JsonObject result) => result["error"]!.GetValue<int>();

    private static long PrepareId(JsonObject result)
    {
        Assert.Equal(0, ClickError(result));
        return result["merchant_prepare_id"]!.GetValue<long>();
    }

    [Fact]
    public async Task SyntheticPaymentRouteRequiresTestHostAndProviderRole()
    {
        await using var api = NewApi();
        await Seed(api, individual: 1, bags: 1);
        using var customer = api.SignedClient(Customer, "customer");
        var id = Value(await Create(customer, Guid.NewGuid(), Item()), "id");
        var path = $"/api/test/branches/{Branch}/reservations/{id}/payment-events";
        var payment = new { eventId = "synthetic-event", chargeId = "synthetic-charge", amount = 5000, currency = "UZS", outcome = 2 };
        await Post(customer, path, payment, HttpStatusCode.Forbidden);

        await using var production = new ApiFactory(databaseConnection);
        using var provider = production.SignedClient(Provider, "test-payment-provider");
        await Post(provider, path, payment, HttpStatusCode.NotFound);
        Assert.Empty((await Get(customer, CustomerRoute(Branch, id)))["payments"]!.AsArray());
    }

    [Fact]
    public async Task SalesPauseKeepsExistingPickupValidAndLastBagConsumesTransferredStock()
    {
        await using var api = NewApi();
        var bag = await Seed(api, individual: 1, bags: 1);
        using var customer = api.SignedClient(Customer, "customer");
        using var staff = api.SignedClient(Staff, "staff");
        using var provider = api.SignedClient(Provider, "test-payment-provider");
        var batch = new { barcode = "0123456789012", expiryDate = PickupDate };
        await Post(staff, StaffRoute(Branch) + "/transfers", new { batch, bagId = bag }, HttpStatusCode.NoContent);
        var order = await Create(customer, Guid.NewGuid(), Bag(bag));
        var id = Value(order, "id");
        await Payment(provider, id, "bag-paid", "bag-charge", amount: 15000);
        await Post(staff, StaffRoute(Branch) + "/batches/pause", new { batch }, HttpStatusCode.NoContent);
        await Post(staff, StaffRoute(Branch) + $"/bags/{bag}/pause", new { }, HttpStatusCode.NoContent);
        await Post(staff, StaffRoute(Branch) + $"/reservations/{id}/ready", new { }, HttpStatusCode.OK);
        clock.Now = WorkflowClock.Start;
        var token = Value(order, "pickupToken");
        await Post(staff, StaffRoute(Branch) + "/pickup/scan", new { token }, HttpStatusCode.OK);
        await Post(staff, StaffRoute(Branch) + "/pickup/handover", new { token, goodsChecked = true }, HttpStatusCode.OK);

        var inventory = await Get(staff, StaffRoute(Branch) + "/inventory");
        Assert.Empty(inventory["transfers"]!.AsArray());
        var stock = Assert.Single(inventory["batches"]!.AsArray())!["offer"]!["stock"]!;
        Assert.Equal(19, stock["total"]!.GetValue<int>());
        await Put(staff, StaffRoute(Branch) + "/batches", new
        {
            batch,
            details = new { name = "Kefir", pickupDate = PickupDate, safeCutoff = PickupDate + "T21:00:00" },
            total = 0,
            allocated = 0,
            unitPrice = 5000
        }, HttpStatusCode.NoContent);
    }

    private async Task<HttpResponseMessage[]> RaceBranchRequests(Func<Task<HttpResponseMessage>> first,
        Func<Task<HttpResponseMessage>> second)
    {
        await using var connection = new NpgsqlConnection(databaseConnection);
        await connection.OpenAsync();
        await using var blocker = await connection.BeginTransactionAsync();
        await using var holdBranch = new NpgsqlCommand(
            "SELECT branch_id FROM branch_inventory WHERE branch_id = @id FOR UPDATE", connection, blocker);
        holdBranch.Parameters.AddWithValue("id", Branch);
        await holdBranch.ExecuteScalarAsync();

        var firstRequest = first();
        var secondRequest = second();
        try
        {
            await using var observer = new NpgsqlConnection(databaseConnection);
            await observer.OpenAsync();
            await using var waiting = new NpgsqlCommand("""
                SELECT count(*) FROM pg_stat_activity
                WHERE datname = current_database() AND wait_event_type = 'Lock' AND query LIKE 'SELECT state%FOR UPDATE'
                """, observer);
            using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(15));
            while ((long)(await waiting.ExecuteScalarAsync(deadline.Token))! < 2)
            {
                await Task.Delay(25, deadline.Token);
            }
        }
        finally
        {
            await blocker.RollbackAsync();
        }

        return await Task.WhenAll(firstRequest, secondRequest);
    }

    private ApiFactory NewApi() => new(databaseConnection, clock);

    private static string StaffRoute(Guid branchId) => $"/api/v1/staff/branches/{branchId}";
    private static string CustomerRoute(Guid branchId, string? id = null) =>
        $"/api/v1/branches/{branchId}/reservations" + (id is null ? "" : $"/{id}");

    private static object Item(int quantity = 1) => new { branchId = Branch, batch = new { barcode = "0123456789012", expiryDate = PickupDate }, quantity };
    private static object Bag(Guid bagId, int quantity = 1, Guid? branchId = null) => new { branchId = branchId ?? Branch, bagId, quantity };

    private static async Task<Guid> Seed(ApiFactory api, int individual, int bags, Guid? branchId = null)
    {
        var id = branchId ?? Branch;
        var staffId = id == Branch ? Staff : OtherStaff;
        using var staff = api.SignedClient(staffId, "staff");
        using var op = api.SignedClient(Guid.NewGuid(), "operator");
        await Put(op, $"/api/v1/operations/branches/{id}", new
        {
            name = "Synthetic Branch",
            address = "Example Street",
            timeZoneId = "Asia/Tashkent",
            staff = new[] { staffId, SecondStaff }
        }, HttpStatusCode.Created);
        await Schedule(staff, id, PickupDate);
        await Post(staff, StaffRoute(id) + "/batches", new
        {
            batch = new { barcode = "0123456789012", expiryDate = PickupDate },
            details = new { name = "Kefir", pickupDate = PickupDate, safeCutoff = PickupDate + "T21:00:00" },
            total = 20,
            allocated = individual,
            unitPrice = 5000
        }, HttpStatusCode.Created);
        return await PublishBag(api, id, staffId, PickupDate, bags);
    }

    private static async Task<Guid> PublishBag(ApiFactory api, Guid branchId, Guid staffId, string date, int prepared)
    {
        using var staff = api.SignedClient(staffId, "staff");
        if (date != PickupDate)
        {
            await Schedule(staff, branchId, date);
        }

        var bag = await Post(staff, StaffRoute(branchId) + "/bags", new
        {
            details = new { name = "Bakery bag", pickupDate = date, safeCutoff = date + "T21:00:00" },
            prepared,
            unitPrice = 15000
        }, HttpStatusCode.Created);
        return bag!["id"]!.GetValue<Guid>();
    }

    private static async Task Schedule(HttpClient staff, Guid branchId, string date)
    {
        await Put(staff, StaffRoute(branchId) + "/opening-hours", new { date, opens = "09:00:00", closes = "21:00:00" }, HttpStatusCode.NoContent);
        await Put(staff, StaffRoute(branchId) + "/pickup-windows", new { date, start = "18:00:00", end = "20:00:00" }, HttpStatusCode.NoContent);
    }

    private static async Task<JsonNode> Create(HttpClient client, Guid requestId, params object[] lines) =>
        (await Post(client, CustomerRoute(Branch), new { requestId, lines }, HttpStatusCode.Created))!;

    private static Task<JsonNode?> Payment(HttpClient provider, string id, string eventId, string chargeId, decimal amount = 5000,
        int outcome = 2) => Post(provider, $"/api/test/branches/{Branch}/reservations/{id}/payment-events",
        new { eventId, chargeId, amount, currency = "UZS", outcome }, HttpStatusCode.NoContent);

    private static void AssertPayment(JsonNode order, string charge, string status)
    {
        var result = Assert.Single(order["payments"]!.AsArray(), payment => Value(payment!, "chargeId") == charge);
        Assert.Equal(status, Value(result!, "status"));
    }

    private static void AssertRefund(JsonNode order, string charge, string reason, decimal amount = 5000)
    {
        var refund = Assert.Single(order["refunds"]!.AsArray());
        Assert.Equal(charge, Value(refund!, "chargeId"));
        Assert.Equal(reason, Value(refund!, "reason"));
        Assert.Equal("Pending", Value(refund!, "status"));
        Assert.Equal(amount, refund!["amount"]!.GetValue<decimal>());
    }

    private static async Task<int> ItemAvailability(HttpClient staff)
    {
        var inventory = await Get(staff, StaffRoute(Branch) + "/inventory");
        return Assert.Single(inventory["batches"]!.AsArray())!["offer"]!["stock"]!["available"]!.GetValue<int>();
    }

    private static async Task<JsonNode> Get(HttpClient client, string path)
    {
        using var response = await client.GetAsync(path);
        await RequireStatus(response, HttpStatusCode.OK, path);
        return (await response.Content.ReadFromJsonAsync<JsonNode>())!;
    }

    private static async Task<JsonNode?> Post(HttpClient client, string path, object body, HttpStatusCode expected)
    {
        using var response = await client.PostAsJsonAsync(path, body);
        await RequireStatus(response, expected, path);
        return (expected == HttpStatusCode.OK || expected == HttpStatusCode.Created) && response.Content.Headers.ContentType is not null
            ? await response.Content.ReadFromJsonAsync<JsonNode>() : null;
    }

    private static async Task Put(HttpClient client, string path, object body, HttpStatusCode expected)
    {
        using var response = await client.PutAsJsonAsync(path, body);
        await RequireStatus(response, expected, path);
    }

    private static async Task RequireStatus(HttpResponseMessage response, HttpStatusCode expected, string path) =>
        Assert.True(response.StatusCode == expected, $"{path} expected {expected}, got {response.StatusCode}: {await response.Content.ReadAsStringAsync()}");

    private static string Value(JsonNode node, string property) => node[property]!.GetValue<string>();

    private async Task DatabaseCommand(string sql)
    {
        await using var connection = new NpgsqlConnection(serverConnection);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync();
    }

    private sealed class WorkflowClock : TimeProvider
    {
        public static readonly DateTimeOffset Start = new(2030, 12, 2, 13, 0, 0, TimeSpan.Zero);
        public DateTimeOffset Now { get; set; } = Start.AddHours(-1);
        public override DateTimeOffset GetUtcNow() => Now;
    }
}
