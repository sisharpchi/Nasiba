# Nasiba MVP Workflows

## Role Responsibilities

| Action | Owner | Observable outcome |
| --- | --- | --- |
| Prepare a branch | Pilot operator and branch lead | Correct address, map pin, staff assignment, hours, dated pickup windows, and pickup location |
| Publish a batch or bag | Branch staff | Price, allocated quantity, and safe window for the selected branch |
| Reserve offers | Customer | Selected quantity, recorded price, dated pickup window, in-app QR code, and awaiting payment status |
| Pay online | Customer | Verified payment for the reserved total allows branch preparation |
| Check the allocation | Branch staff | Ready notification once every item is prepared |
| Scan the QR and hand over the order | Branch staff | Successful pickup verification and one handover record for a paid, ready reservation within its confirmed pickup window |
| Handle an incident or missed pickup | Branch staff and pilot operator | Recorded reason, affected reservation, appropriate notification, and inventory recheck |

## One Branch, Two Offer Types

1. The branch lists 3 allocated kefir units and 4 prepared bakery bags. Both types appear at the same map pin.
2. Moving one kefir unit into a bag reduces individual availability to 2. Bag availability reflects the count of prepared bags. Both sides of an allocation transfer succeed together. Staff can move only unreserved units.
3. A customer can select 1 kefir and 1 bag from the same branch. Both lines are reserved together if they share a pickup date and window. A reservation and a bag transfer competing for the last unit can produce only one successful outcome.
4. Staff publish a dated pickup window, for example December 2, 18:00–20:00 in branch local time. The customer sees it before reserving. The reservation retains that date, start, and end time. The window must comply with the applicable food cutoff.
5. The app creates and shows the pickup QR when the reservation is created. The reservation holds both lines and their total until its payment deadline, which cannot extend beyond the applicable pickup or sale cutoff. The customer pays online. Verified provider confirmation for the reserved amount advances the order to preparation. A failed attempt can be retried while the hold is active. Duplicate events record the payment once. A distinct second charge for the same reservation is reconciled and refunded. Payment verified after the unpaid hold has expired enters refund handling.
6. Staff check the goods, package, and expiry, then mark the paid reservation ready. At pickup, the customer opens the reservation in the app and shows the same QR code. Staff scan it through the partner workflow. The system checks payment, readiness, branch, the exact dated window, and whether the reservation was already collected. Staff check the goods and complete handover after verification succeeds. Pickup completes the existing reservation without an additional payment. After a connectivity issue, the shift lead can reconcile a single physical handover that occurred within the permitted window.

## Exceptions

- Reject a request with insufficient stock. If the branch cannot prepare a paid reservation within its pickup window, cancel it, record the reason, notify the customer, and initiate a refund.
- Schedule edits apply to new reservations. If the branch cannot honor an already-paid window, notify the customer and use the cancellation and refund flow. Customer cancellations and missed pickups follow D10.
- When a customer cancels or misses pickup, keep the allocation off sale until branch staff check it and reopen it.
- If a safety cutoff, damaged package, or incorrect batch blocks an offer, existing ready reservations cannot be handed over. If one line is affected, the pilot cancels the full reservation and the customer can select offers again.
- Apply the earliest relevant cutoff of the bag contents. Display allergen information according to the branch's verification procedures. Show a discount percentage when the reference price is verified.
- If the customer denies location access, offer manual area selection. If a download link is unavailable, show the pilot status on the landing page.
- Open settings are tracked in the [decision log](../../../docs/DECISIONS.md). The 10-minute example hold, 18:00–20:00 window, 3-unit quantities, prices, and dates in the specifications are test fixtures. Set pilot values separately.

## Readiness

Test customer and staff workflows for both offer types on a device, including online payment and a two-device QR scan during the published window. Each task records its specification coverage and evidence in [tasks.md](tasks.md). Sales begin once the [pilot readiness criteria](../../../docs/PILOT.md) are met.

## Shared service and customer cancellation

The installed apps use the shared HTTP service for offer availability and state changes. The database coordinates competing allocation requests and preserves payment and handover outcomes across restarts. Integration tests use separate API instances against the same database. [Backend service requirements](specs/backend-service/spec.md)

Customers open cancellation from their own reservation and see the payment outcome before confirming. The service checks the signed-in customer and current eligibility at submission. The app then shows cancellation or the current reservation status and any applicable refund. [Reservation requirements](specs/reservations/spec.md) · [Pilot proposals](../../../docs/DECISIONS.md#pilot-proposals-for-d08d10)
