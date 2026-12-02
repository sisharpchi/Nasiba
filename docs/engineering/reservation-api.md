# Reservation and Pickup HTTP API

The backend can verify the reservation and handover workflow using signed synthetic identities and provider events. Set `Reservations__HoldMinutes` and `Reservations__RefundPaidCancellation` to enable new reservations. The test host uses 10 minutes and full refunds for eligible paid cancellations. Confirmation checks the server clock against the original pickup start. Missing settings leave creation disabled. The first MVP uses these same hold and eligible paid refund values. New holds end by the original pickup start and unprepared paid orders are cancelled at that start. The Click merchant setup remains pending.

All paths begin with `/api/v1`. Write operations use the same PostgreSQL branch lock as stock and offer changes. The database commits the reservation and inventory together and enforces a unique request identifier per customer. Provider event and charge identifiers are unique within the provider. Each reservation retains its dated pickup window, held quantities, and unit prices.

## Customer operations

The customer must present a signed token with the `customer` role and own the reservation. The API returns `404` for an unknown or unowned reservation. Customer responses use `Cache-Control: no-store`.

| Method and path | Result |
| --- | --- |
| `POST /branches/{branchId}/reservations` | Send `requestId` and `lines`. Each line has `branchId`, `quantity`, and exactly one of `batch` or `bagId`. Mixed orders must share a branch and dated window. Returns `201` for a new reservation and `200` for replay of the same selection. Returns `409` if availability changed or the request identifier was used with a different selection. |
| `GET /branches/{branchId}/reservations/{id}` | Gets the held lines, original pickup window and total in UZS, hold deadline, current reservation state, payment and refund outcomes, and pickup token. |
| `GET /branches/{branchId}/reservations/{id}/qr` | Gets the opaque `token` and current reservation status. The token is generated at reservation creation and stays the same through readiness. |
| `GET /branches/{branchId}/reservations/{id}/cancellation` | Gets `eligible`, the original pickup start as `cutoff`, and the previewed `refundAmount` under the configured rules. |
| `GET /branches/{branchId}/reservations/{id}/notifications` | Lists persisted `Ready` and `BranchCancellation` notices for the owner. |
| `POST /branches/{branchId}/reservations/{id}/cancellation` | Rechecks eligibility, records the outcome, and returns the updated reservation. A successful cancellation can be replayed. Returns `409` once the cutoff or a terminal state prevents cancellation. |

## Staff operations

These paths are relative to `/staff/branches/{branchId}`. The caller must have the `staff` role and a current assignment to the branch.

| Method and path | Result |
| --- | --- |
| `GET /reservations` | Gets the preparation, ready, and stock recheck queue. It updates reservations whose hold or pickup deadline has passed. The API cancels an unprepared paid reservation at pickup start and records a ready no-show at pickup end. |
| `POST /reservations/{id}/ready` | Confirms readiness after verified payment and a stock safety check. |
| `POST /reservations/{id}/cancel` | Cancels an active reservation the branch cannot fulfill and records a pending refund for the accepted payment. |
| `POST /reservations/{id}/stock-recheck` | Send `returnToSale` after inspecting closed reservation stock. Only eligible stock can return to sale. A repeated confirmation keeps the first stock outcome. |
| `POST /pickup/scan` | Send `token`. Records a verified scan for a paid, ready, safe reservation during its original window. The start is inclusive and the end is exclusive. For an ineligible order in the assigned branch, the `409` problem includes `pickupStatus` so staff can distinguish unpaid, paid and awaiting preparation, and already collected orders. |
| `POST /pickup/handover` | Send `token` and `goodsChecked`. Rechecks eligibility, requires a verified scan, and records one handover. Repeated scans or handovers are rejected. |
| `POST /reservations/{id}/reconcile-handover` | Also requires the `shift-lead` role. Send `actualHandoverAt` and `goodsHandedOver` after verifying a physical handover that could not be saved. Requires an eligible scan and an in-window handover time before any stock recheck. Replaying the same reconciliation returns the same handover. |
| `POST /unsafe-offer` | Send `reason` and exactly one of `batch` or `bagId`. Pauses the affected offer, records the incident, and cancels affected active reservations. Affected bags include bags with a transferred unit from the specified batch. Paid cancellations create pending refunds. An operator can use the same operation at `/operations/branches/{branchId}/unsafe-offer`. |

The inventory pause operations stop new sales. Existing reservations retain pickup eligibility when staff use a sales pause. Use the unsafe-offer operation for a safety suspension. It removes affected stock from sale and cancels affected reservations.

Cancelled and expired stock remains held until checked by staff. For existing bag publications, the staff inventory edit field `prepared` covers both available and held units. Transferred ingredients are allocated to the prepared offer because the stock API identifies bags by offer. When the last available or held bag leaves without resale, the backend removes the shared transfer allocation and deducts those ingredients from physical batch stock. The branch queue, owner reads, and relevant state-changing actions evaluate deadlines on access. Ready and branch-cancellation notification intents are recorded transactionally and deduplicated. The customer API supplies these notices for presentation in the Flutter app.

## Payments and refunds

The service applies normalized provider events and records payment and refund outcomes. Only a verified confirmation for the held UZS total within the hold advances an unpaid reservation. An amount or currency mismatch enters reconciliation. A verified late charge or a distinct second charge creates a pending refund intent. A repeated event or confirmation for the same charge preserves the original payment. Refund execution and status updates require the live provider integration.

The synthetic event endpoint is only registered in the `Testing` environment and requires the `test-payment-provider` role. The API does not accept customer-declared payment status. Flutter can perform the synthetic reservation, notification and QR workflows using scoped debug identities. Live checkout verification and refund execution remain open. Installed customer and staff device evidence is tracked in #9.

## Click Shop API

The Click adapter is available only in the `Testing` environment with `Click__ServiceId`, `Click__MerchantId`, `Click__MerchantUserId`, and `Click__Secret` configured. The tests use synthetic IDs and keep requests local. [Click Shop API](https://docs.click.uz/shop-api/requests) · [Click Merchant API](https://docs.click.uz/merchant-api/requests) · [Click Shop reference implementation](https://github.com/click-llc/click-integration-php) · [Click-hosted checkout reference](https://github.com/click-llc/woocommerce-clickuz-gateway/blob/master/include/class-wc-gateway-clickuz.php)

- `GET /branches/{branchId}/reservations/{id}/click-checkout` supplies the owner with the Click-hosted URL and the hold deadline. The server uses the saved reservation total and reference.
- `POST /payments/click/prepare` validates the signature and reserved amount and records a durable preparation ID and pending payment attempt. `POST /payments/click/complete` validates the signature and the matching preparation and records the outcome under the branch transaction. A replay preserves the original outcome. A separate successful charge or a successful charge after expiry records a refund intent.
- Live enablement requires an approved Click merchant configuration, checkout return behavior, callback verification and a successful charge and refund rehearsal.
