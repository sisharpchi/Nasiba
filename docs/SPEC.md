# Nasiba Product Specification

## 1. Goal

A customer finds discounted food at a nearby branch, reserves the desired quantity, and picks it up during the available window. A partner earns additional revenue from food fit for sale. The pilot measures offer density, inventory accuracy, pickup completion, and staff workload per shift.

## 2. MVP Scope

- **Flutter/Dart mobile app.** List and map, offer type and category filters, directions to the branch, offer details, reservations, status, and pickup codes.
- **.NET 10 backend.** Manages branches, offers, batches, allocations, reservations, handovers, and permissions. Partner and pilot operator actions follow the same product rules.
- **React public landing page.** Explains Nasiba, both offer types, pickup, pilot coverage, and how to become a partner. The public site directs visitors to the mobile app to reserve during the pilot.
- **Partner workflow.** Publish items and bags, update inventory, prepare reservations, verify pickup codes, and report incidents. A role-specific area in the Flutter app is proposed for the MVP.
- **Later changes.** Online payments, ERP/POS integration, delivery, multi-branch orders, and a Telegram Mini App. The pilot will help determine which of these to pursue.

## 3. Roles

| Role | Responsibility |
| --- | --- |
| Customer | View offers, create or cancel their own reservations, and present a pickup code |
| Branch staff | Manage offers, inventory, preparation, and handover for their assigned branch |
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
| NAS-02 | Batches with the same barcode and different expiry dates are handled separately. The EAN identifies the product. Staff verify the date on the package. |
| NAS-03 | Public availability reflects the allocation open for reservation. At any given time, a physical unit can be in either the Nasiba allocation or the walk-in inventory. |
| NAS-04 | Only available, unreserved units may move from an individual offer into a bag. A unit can belong to only one of those allocations at a time. Standalone bakery bag offers count prepared bags. |
| NAS-05 | A successful request reserves all selected units together. Insufficient stock causes the entire request to fail. A retry of the same request returns the original reservation. |
| NAS-06 | Once the reservation is ready, the app reveals the pickup code and details. A reservation belongs to one branch and may contain both offer types. |
| NAS-07 | When a reservation is cancelled or uncollected, staff make the allocation available again after confirming the food is still available and fit for sale. |
| NAS-08 | An offer closes when the product or shift cutoff is reached. The system blocks reservations and handovers involving ineligible food or food outside the approved window. Follow the manufacturer's storage instructions. A bag uses the earliest applicable cutoff of its contents. |
| NAS-09 | The proposed pilot flow uses payment at the register and a single fiscal sale. The reservation retains the confirmed price. A pickup code belongs to one reservation and branch. A repeated handover is counted only once. |
| NAS-10 | Staff actions are limited to authorized branches. Customers can view the full details and pickup codes of their own reservations only. Changes to price, quantity, status, and exceptions are recorded. |
| NAS-11 | When a quality issue or wrong batch is identified, pause the offer immediately, close affected active reservations, notify customers, and record the reason. |
| NAS-12 | The landing page explains both offer types and how pickup works. Show a download link when available. Display confirmed pilot coverage and contact details. |

## 6. Reservation States

| State | Next state and condition |
| --- | --- |
| Awaiting confirmation | Staff verify the allocation → Ready. Customer or staff cancel → Cancelled. Confirmation window closes → Expired. |
| Ready | Correct code, branch, product, and pickup window, followed by a completed register sale → Collected. Valid cancellation or quality issue → Cancelled. Pickup window closes → Expired. |
| Collected / Cancelled / Expired | Terminal state. Repeating the same action creates no additional handover or allocation. |

Product expiry and the reservation pickup cutoff are separate data points. A reservation can **expire** while the food is still fit for sale.

## 7. Launch Conditions

Confirm branch terms, storage and allergen procedures, pickup windows, payment and receipt handling, task owners, and the support channel using the [pilot plan](PILOT.md) and [decision log](DECISIONS.md). Verify requirements applicable on the launch date for package information, expired goods, retail, and personal data. [Consumer protection](https://lex.uz/docs/-4704) · [Food safety](https://lex.uz/docs/-20326) · [Electronic commerce](https://lex.uz/docs/-6213382) · [Personal data](https://lex.uz/docs/-4396419)
