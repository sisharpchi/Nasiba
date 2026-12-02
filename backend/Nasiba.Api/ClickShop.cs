using System.Globalization;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;

namespace Nasiba.Api;

internal static class ClickShop
{
    private const string Provider = "click";
    private const string Checkout = "https://my.click.uz/services/pay";

    public static void MapClickShop(this WebApplication app)
    {
        // The merchant configuration and live payment/refund flow still need verification with Click.
        if (!app.Environment.IsEnvironment("Testing") ||
            app.Configuration.GetValue<long>("Click:ServiceId") is not > 0 ||
            app.Configuration.GetValue<long>("Click:MerchantId") is not > 0 ||
            app.Configuration.GetValue<long>("Click:MerchantUserId") is not > 0 ||
            app.Configuration["Click:Secret"] is not { Length: > 0 } secret)
        {
            return;
        }

        var serviceId = app.Configuration["Click:ServiceId"]!;
        var merchantId = app.Configuration["Click:MerchantId"]!;
        var merchantUserId = app.Configuration["Click:MerchantUserId"]!;
        app.MapGet("/api/v1/branches/{branchId:guid}/reservations/{reservationId:guid}/click-checkout",
            (Guid branchId, Guid reservationId, ClaimsPrincipal user, HttpContext context, InventoryDatabase db,
                TimeProvider clock, CancellationToken ct) =>
            {
                context.Response.Headers.CacheControl = "no-store";
                return ReservationEndpoints.WithOwner(db, clock, branchId, reservationId, ReservationEndpoints.Subject(user),
                    (order, _) => order.Status != ReservationStatus.AwaitingPayment || order.Total <= 0 || decimal.Round(order.Total, 2) != order.Total
                        ? Results.Conflict()
                        : Results.Ok(new
                        {
                            url = QueryHelpers.AddQueryString(Checkout, new Dictionary<string, string?>
                            {
                                ["service_id"] = serviceId,
                                ["merchant_id"] = merchantId,
                                ["merchant_user_id"] = merchantUserId,
                                ["transaction_param"] = order.Id.ToString("N"),
                                ["amount"] = order.Total.ToString("0.00", CultureInfo.InvariantCulture)
                            }),
                            holdUntil = order.PaymentDeadline
                        }), ct);
            }).RequireAuthorization(policy => policy.RequireRole("customer"));

        var callbacks = app.MapGroup("/api/v1/payments/click");
        callbacks.MapPost("/prepare", (HttpRequest request, InventoryDatabase db, TimeProvider clock, CancellationToken ct) =>
            Handle(request, db, clock, serviceId, secret, complete: false, ct))
            .WithMetadata(new RequestSizeLimitAttribute(8192));
        callbacks.MapPost("/complete", (HttpRequest request, InventoryDatabase db, TimeProvider clock, CancellationToken ct) =>
            Handle(request, db, clock, serviceId, secret, complete: true, ct))
            .WithMetadata(new RequestSizeLimitAttribute(8192));
    }

    private static async Task<IResult> Handle(HttpRequest request, InventoryDatabase db, TimeProvider clock,
        string serviceId, string secret, bool complete, CancellationToken ct)
    {
        if (request.ContentType?.Split(';', 2)[0].Trim() is not { } contentType ||
            !contentType.Equals("application/x-www-form-urlencoded", StringComparison.OrdinalIgnoreCase))
        {
            return Reply(-8, "Invalid Click request");
        }

        IFormCollection form;
        try
        {
            form = await request.ReadFormAsync(ct);
        }
        catch (InvalidDataException)
        {
            return Reply(-8, "Invalid Click request");
        }

        string Field(string key) => form.TryGetValue(key, out var values) && values.Count == 1 ? values.ToString() : "";
        var transaction = Field("click_trans_id");
        var reference = Field("merchant_trans_id");
        var amountText = Field("amount");
        var action = Field("action");
        var signedAt = Field("sign_time");
        var signature = Field("sign_string");
        var prepareText = complete ? Field("merchant_prepare_id") : "";
        var prepareId = 0L;
        if (!ParseId(transaction, out var transactionId) || !Guid.TryParseExact(reference, "N", out var reservationId) ||
            !ParseId(Field("click_paydoc_id"), out _) ||
            !decimal.TryParse(amountText, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var amount) ||
            amount <= 0 || decimal.Round(amount, 2) != amount || signedAt.Length != 19 ||
            !int.TryParse(Field("error"), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var error) ||
            complete && !ParseId(prepareText, out prepareId))
        {
            return Reply(-8, "Invalid Click request");
        }

        if (action != (complete ? "1" : "0"))
        {
            return Reply(-3, "Unsupported action");
        }

        if (Field("service_id") != serviceId || !Verify(signature,
            string.Concat(transaction, serviceId, secret, reference, prepareText, amountText, action, signedAt)))
        {
            return Reply(-1, "Signature check failed");
        }

        var branchId = await db.FindReservationBranch(reservationId, ct);
        if (branchId is null)
        {
            return Reply(-5, "Reservation not found");
        }

        return await db.Change(branchId.Value, async (_, store) =>
        {
            if (await store.Find(branchId.Value, reservationId) is not { } order)
            {
                return Reply(-5, "Reservation not found");
            }

            var service = long.Parse(serviceId, CultureInfo.InvariantCulture);
            var previous = await store.FindClickPreparation(service, transactionId);
            var charge = FormattableString.Invariant($"{service}:{transactionId}");
            if (complete)
            {
                if (previous is null || previous.Id != prepareId || previous.ReservationId != reservationId)
                {
                    return Reply(-6, "Preparation not found");
                }

                if (previous.Amount != amount)
                {
                    return Reply(-2, "Incorrect amount");
                }

                if (previous.CompletionError is { } completed)
                {
                    return Completion(completed, transactionId, reference, prepareId);
                }

                await store.ApplyDeadline(order, clock.GetUtcNow());
                var outcome = error < 0 ? ProviderOutcome.Failed : ProviderOutcome.Verified;
                if (error > 0)
                {
                    return Reply(-8, "Invalid Click request");
                }


                order.ApplyPayment(Provider, new VerifiedProviderEvent(charge, charge, amount, "UZS", outcome));
                var completionError = outcome == ProviderOutcome.Failed ? -9 : 0;
                await store.CompleteClickPreparation(prepareId, completionError);
                await store.Save(order);
                return Completion(completionError, transactionId, reference, prepareId);
            }

            if (error != 0)
            {
                return Reply(-8, "Invalid Click request");
            }

            await store.ApplyDeadline(order, clock.GetUtcNow());
            if (previous is { CompletionError: not null } completedPreparation)
            {
                return Preparation(completedPreparation, reservationId, transactionId, reference, amount);
            }

            if (order.Status != ReservationStatus.AwaitingPayment)
            {
                return order.Payments.Any(payment => payment.Status == PaymentStatus.Accepted)
                    ? Reply(-4, "Already paid") : Reply(-9, "Reservation closed");
            }

            if (order.Total != amount)
            {
                return Reply(-2, "Incorrect amount");
            }


            var prepared = previous ?? await store.CreateClickPreparation(service, transactionId, reservationId, amount);
            if (previous is null && prepared.ReservationId == reservationId)
            {
                order.ApplyPayment(Provider, new VerifiedProviderEvent(charge, charge, amount, "UZS", ProviderOutcome.Pending));
                await store.Save(order);
            }

            return Preparation(prepared, reservationId, transactionId, reference, amount);
        }, ct);
    }

    private static IResult Preparation(ClickPreparation preparation, Guid reservationId, long transactionId,
        string reference, decimal amount)
    {
        if (preparation.ReservationId != reservationId)
        {
            return Reply(-6, "Transaction belongs to another preparation");
        }

        if (preparation.Amount != amount)
        {
            return Reply(-2, "Incorrect amount");
        }

        return preparation.CompletionError switch
        {
            -9 => Reply(-9, "Transaction cancelled"),
            0 => Reply(-4, "Already paid"),
            _ => Results.Ok(new
            {
                click_trans_id = transactionId,
                merchant_trans_id = reference,
                merchant_prepare_id = preparation.Id,
                error = 0,
                error_note = "Success"
            })
        };
    }

    private static IResult Completion(int error, long transactionId, string reference, long prepareId) =>
        Results.Ok(new
        {
            click_trans_id = transactionId,
            merchant_trans_id = reference,
            merchant_confirm_id = prepareId,
            error,
            error_note = error == 0 ? "Success" : "Transaction cancelled"
        });

    private static IResult Reply(int error, string note) => Results.Ok(new { error, error_note = note });

    private static bool ParseId(string value, out long id) =>
        long.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out id) && id > 0;

    private static bool Verify(string signature, string payload)
    {
        Span<byte> supplied = stackalloc byte[16];
        // Click Shop uses MD5 for protocol compatibility.
        return signature.Length == 32 &&
            Convert.FromHexString(signature, supplied, out _, out _) == System.Buffers.OperationStatus.Done &&
            CryptographicOperations.FixedTimeEquals(supplied, MD5.HashData(Encoding.UTF8.GetBytes(payload)));
    }
}

internal sealed record ClickPreparation(long Id, Guid ReservationId, decimal Amount, int? CompletionError);
