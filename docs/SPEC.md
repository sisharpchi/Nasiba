# Nasiba Product Specification

## 1. Goal

A customer finds discounted food at a nearby branch, reserves the desired quantity, and picks it up during the available window. A partner earns additional revenue from food fit for sale. The pilot measures offer density, inventory accuracy, pickup completion, and staff workload per shift.

## 2. MVP Scope

- **Flutter/Dart mobile app.** List and map, offer type and category filters, directions to the branch, offer details, reservations, online payment, status, and pickup QR codes.
- **.NET 10 backend.** A shared HTTP API manages branches, offers, batches, allocations, reservations, payments, handovers and permissions. A transactional database preserves these records across restarts and coordinates changes from different clients and API instances.
- **React public landing page.** Explains Nasiba, both offer types, pickup, pilot coverage, and how to become a partner. The public site directs visitors to the mobile app to reserve during the pilot.
- **Partner workflow.** In a role-specific area of the Flutter app, branch staff publish items and bags, update inventory, prepare reservations, scan customer pickup QR codes, and report incidents. The MVP UI uses Uzbek in Latin script.
- **Later changes.** ERP/POS integration, delivery, multi-branch orders, and a Telegram Mini App. The pilot will help determine which of these to pursue.

## 3. Roles

| Role | Responsibility |
| --- | --- |
| Customer | View offers, create or cancel their own reservations, pay online, and show the in-app pickup QR code |
| Branch staff | Set daily pickup windows, manage offers and preparation, and scan customer pickup QR codes for their assigned branch |
| Pilot operator | Onboard branches, record incidents, pause offers when warranted, and notify affected reservation holders |
| Founder | Own the pilot scope, partnerships, policies, and release decisions |

## 4. Offer Types

| | Individual Item | Surprise Bag |
| --- | --- | --- |
| Unit | One unit of a known product | One prepared or allocated bag |
| Customer sees | Name, variant or size, price, batch expiry, and reservable quantity | Bag category, price, remaining bags, pickup window, available allergen information, and notice that contents can vary |
| Staff enters | Catalog item, expiry on the package, allocated quantity, and price | Category, prepared or allocated bag count, price, available information about contents, and safe pickup cutoff |
| Shared information | Branch, map pin and address, pickup window, and status | Branch, map pin and address, pickup window, and status |

Both offer types appear on the same map and list. A branch can publish both. Display a bag's reference price when the branch can substantiate it. Food safety and allergen requirements apply even when bag contents vary.

## 5. Business Rules

| ID | Rule |
| --- | --- |
| NAS-01 | An offer belongs to a specific branch. The customer sees the address, directions, price, available quantity, and pickup window. Customers can select an area without granting location access. |
| NAS-02 | Staff look up the product by barcode and may register an unknown product in the branch catalog. Staff verify the date on the package before publication. Batches with the same barcode and different expiry dates are handled separately. |
| NAS-03 | Public availability reflects the allocation open for reservation. At any given time, a physical unit can be in either the Nasiba allocation or the walk-in inventory. |
| NAS-04 | Only available, unreserved units may move from an individual offer into a bag. A unit can belong to only one of those allocations at a time. Standalone bakery bag offers count prepared bags. |
| NAS-05 | A successful request reserves all selected units together. Insufficient stock causes the entire request to fail. A retry of the same request returns the original reservation. |
| NAS-06 | Creating a reservation generates its pickup QR code and displays it in the customer’s reservation details. The same QR code remains available through payment and preparation. The app shows whether pickup is available. A reservation belongs to one branch and one dated pickup window. It may contain both offer types when they share that window. |
| NAS-07 | When a reservation is cancelled or uncollected, staff make the allocation available again after confirming the food is still available and fit for sale. |
| NAS-08 | An offer closes when the product or shift cutoff is reached. The system blocks reservations and handovers involving ineligible food or food outside the approved window. Follow the manufacturer's storage instructions. A bag uses the earliest applicable cutoff of its contents. |
| NAS-09 | The customer reserves first, then pays the reserved total through Click. The hold lasts up to 10 minutes and ends by the original pickup start. Verified payment is required for preparation and pickup. Staff scan the pickup QR code from the customer’s app. The QR code belongs to one reservation and branch and is redeemable once, after verified payment and preparation, during the published pickup window. |
| NAS-10 | Staff actions are limited to authorized branches. Customers can view the full details and pickup QR codes of their own reservations only. Changes to price, quantity, status, and exceptions are recorded. |
| NAS-11 | When a quality issue or wrong batch is identified, pause the offer immediately, close affected active reservations, notify customers, and record the reason. |
| NAS-12 | The landing page explains both offer types and the reserve, pay online, and pickup flow. Show a download link when available. Display confirmed pilot coverage and contact details. |
| NAS-13 | Branch staff publish the pickup date, start time, and end time in branch local time. Both offer types use the branch’s daily pickup window. A window must fit opening hours and food-safety limits for the offer. The customer sees the exact window before reserving. |
| NAS-14 | A reservation retains the published pickup window. Schedule updates apply to new reservations. If a branch cannot honor an existing paid reservation, notify the customer and handle it through cancellation and refund. |
| NAS-15 | Expired unpaid holds cannot become valid reservations through late payment. Verified late charges, duplicate charges, and branch-cancelled paid reservations enter refund handling. Duplicate provider confirmations update the reservation only once. |
| NAS-16 | Customers can request cancellation from their own reservation. Show eligibility and the effect on payment before confirmation, then show the reservation outcome and any applicable refund status. Evaluate D08 and D10 on the server at confirmation. Customers can cancel before the original pickup start and receive a full refund if paid. |

The first MVP shows ready and branch cancellation notifications in the app.

## 6. Reservation States

| State | Next state and condition |
| --- | --- |
| Awaiting payment | Units and price are held. Verified payment during the hold → Paid, awaiting preparation. Unpaid hold expires → Expired. Eligible cancellation → Cancelled. |
| Paid, awaiting preparation | Staff verify the allocation → Ready. Branch cannot fulfill → Cancelled with refund handling. If the pickup window starts before preparation is confirmed, cancel as a branch failure and initiate a full refund. |
| Ready | Verified payment, successful QR scan, correct branch and goods, and the published pickup window → Collected. Valid cancellation or quality issue → Cancelled with the applicable refund handling. Pickup window ends without collection → Expired as a ready no-show, with no refund. |
| Collected / Cancelled / Expired | Terminal state. Repeating the same action creates no additional handover or allocation. |

Product expiry, payment hold expiry, and the pickup cutoff are separate data points. Payment and refund status are tracked independently of the reservation state. Customer cancellations and missed pickups follow the policy in D10.

## 7. Launch Conditions

Confirm branch terms, storage and allergen procedures, branch pickup schedules, payment provider, receipt and refund handling, task owners, and the support channel using the [pilot plan](PILOT.md) and [decision log](DECISIONS.md). Verify requirements applicable on the launch date for package information, expired goods, retail, and personal data. [Consumer protection](https://lex.uz/docs/-4704) · [Food safety](https://lex.uz/docs/-20326) · [Electronic commerce](https://lex.uz/docs/-6213382) · [Personal data](https://lex.uz/docs/-4396419)
