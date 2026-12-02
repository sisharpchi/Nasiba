using System.Security.Cryptography;
using System.Text.Json.Serialization;
using Nasiba.Inventory;

namespace Nasiba.Api;

internal enum ReservationStatus { AwaitingPayment, Paid, Ready, Collected, Cancelled, Expired }
internal enum ProviderOutcome { Pending, Failed, Verified }
internal enum PaymentStatus { Pending, Failed, Accepted, Reconciliation, RefundRequired }
internal sealed record CreateReservation(Guid RequestId, StockRequest[] Lines);
internal sealed record VerifiedProviderEvent(string EventId, string ChargeId, decimal Amount, string Currency, ProviderOutcome Outcome);
internal sealed record Payment(string Provider, string ChargeId, decimal Amount, string Currency, PaymentStatus Status);
internal sealed record Refund(Guid Id, string Provider, string ChargeId, decimal Amount, string Currency, string Reason, string Status = "Pending");
internal sealed record Handover(Guid Id, Guid StaffId, DateTimeOffset At, DateTimeOffset RecordedAt, bool Reconciled = false);
internal sealed record PickupScan(string Token);
internal sealed record ConfirmHandover(string Token, bool GoodsChecked);
internal sealed record ReconcileHandover(DateTimeOffset ActualHandoverAt, bool GoodsHandedOver);
internal sealed record StockRecheck([property: JsonRequired] bool ReturnToSale);
internal sealed record VerifiedStockRecheck(Guid StaffId, DateTimeOffset At, bool ReturnedToSale);
internal sealed record UnsafeOffer(BatchKey? Batch, Guid? BagId, string Reason);
internal sealed record SafetyIncident(Guid Id, string Reason, Guid RecordedBy, DateTimeOffset At);
internal sealed record ReservationPolicy(int HoldMinutes, bool RefundPaidCancellation);

internal sealed class Reservation
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public Guid BranchId { get; init; }
    public Guid CustomerId { get; init; }
    public Guid RequestId { get; init; }
    public required PickupWindow Pickup { get; init; }
    public required HeldStock[] Lines { get; init; }
    public DateTimeOffset HoldUntil { get; init; }
    public DateTimeOffset PickupStarts { get; init; }
    public DateTimeOffset PickupEnds { get; init; }
    [JsonIgnore]
    public DateTimeOffset PaymentDeadline => HoldUntil < PickupStarts ? HoldUntil : PickupStarts;
    public decimal Total { get; init; }
    public string PickupToken { get; init; } = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
    public ReservationStatus Status { get; set; }
    public List<Payment> Payments { get; init; } = [];
    public List<Refund> Refunds { get; init; } = [];
    public Handover? Handover { get; set; }
    public DateTimeOffset? FirstVerifiedScanAt { get; set; }
    public string? ClosureReason { get; set; }
    public VerifiedStockRecheck? StockRecheck { get; set; }
    public SafetyIncident? SafetyIncident { get; set; }

    public bool CanCancel(DateTimeOffset now) =>
        now < PickupStarts && Status is ReservationStatus.AwaitingPayment or ReservationStatus.Paid or ReservationStatus.Ready;

    public void CloseAtDeadline(DateTimeOffset now)
    {
        if (Status == ReservationStatus.AwaitingPayment && now >= PaymentDeadline)
        {
            Status = ReservationStatus.Expired;
            ClosureReason = "PaymentHoldExpired";
        }
        else if (Status == ReservationStatus.Paid && now >= PickupStarts)
        {
            Cancel("BranchUnprepared", refundPaid: true);
        }
        else if (Status == ReservationStatus.Ready && now >= PickupEnds)
        {
            Status = ReservationStatus.Expired;
            ClosureReason = "MissedPickup";
        }
    }

    public void Cancel(string reason, bool refundPaid)
    {
        if (refundPaid && Payments.SingleOrDefault(payment => payment.Status == PaymentStatus.Accepted) is { } paid)
        {
            AddRefund(paid, reason);
        }

        Status = ReservationStatus.Cancelled;
        ClosureReason = reason;
    }

    public void ApplyPayment(string provider, VerifiedProviderEvent confirmation)
    {
        var existing = Payments.FindIndex(payment =>
            payment.Provider == provider && payment.ChargeId == confirmation.ChargeId);
        if (existing >= 0 && (Payments[existing].Status is PaymentStatus.Accepted or PaymentStatus.Reconciliation or PaymentStatus.RefundRequired ||
            Payments[existing].Status == PaymentStatus.Failed && confirmation.Outcome == ProviderOutcome.Pending))
        {
            return;
        }

        var status = confirmation.Outcome switch
        {
            ProviderOutcome.Pending => PaymentStatus.Pending,
            ProviderOutcome.Failed => PaymentStatus.Failed,
            _ when Status != ReservationStatus.AwaitingPayment && (Status is ReservationStatus.Expired or ReservationStatus.Cancelled ||
                Payments.Any(payment => payment.Status == PaymentStatus.Accepted)) => PaymentStatus.RefundRequired,
            _ when confirmation.Amount != Total || confirmation.Currency != "UZS" => PaymentStatus.Reconciliation,
            _ => PaymentStatus.Accepted
        };

        var record = new Payment(provider, confirmation.ChargeId, confirmation.Amount, confirmation.Currency, status);
        if (status == PaymentStatus.Accepted)
        {
            Status = ReservationStatus.Paid;
        }
        else if (status == PaymentStatus.RefundRequired)
        {
            AddRefund(record, Payments.Any(payment => payment.Status == PaymentStatus.Accepted) ? "AdditionalCharge" : "InactiveReservation");
        }

        if (existing >= 0)
        {
            Payments[existing] = record;
        }
        else
        {
            Payments.Add(record);
        }
    }

    private void AddRefund(Payment payment, string reason) =>
        Refunds.Add(new Refund(Guid.NewGuid(), payment.Provider, payment.ChargeId, payment.Amount, payment.Currency, reason));
}
