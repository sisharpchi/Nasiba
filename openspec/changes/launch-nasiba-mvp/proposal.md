# Launch the Nasiba MVP

## Why

Customers who find a discounted offer nearby need to know the availability and pickup terms before leaving for the branch. Branch staff need to prepare confirmed reservations and keep track of quantities during their shift.

## What Changes

- Pilot Individual Items and Surprise Bag offers in one area.
- Provide a customer list and map, reservations, online payment, status, and in-app pickup QR codes in Flutter/Dart.
- Enforce branch, offer, allocation, reservation, payment and handover rules through a shared .NET 10 API and transactional storage.
- Let branch staff publish exact daily pickup windows and manage offers and paid reservations.
- Provide a public React landing page and a partner contact channel.

## Capabilities

### New Capabilities

- `nearby-discovery` — nearby offers, location, list and map, and offer details.
- `branch-offers` — branches, product batch offers, and Surprise Bag offers.
- `offer-inventory` — physical allocation, shared inventory, and concurrent reservations.
- `reservations` — single-branch reservations, status, ready notifications, and cancellation.
- `online-payments` — payment after reservation, retries, and refunds.
- `pickup` — branch-defined daily windows, staff scanning of customer pickup QR codes, and one-time paid handovers.
- `pilot-operations` — permissions, quality incidents, records, and metrics.
- `public-landing` — project introduction, both offer types, coverage, available links, and partner call to action.
- `backend-service` — shared API contracts, versioned migrations and durable state across clients and restarts.

### Modified Capabilities

None. This is the first change.

## Impact

This change covers Flutter/Dart, .NET 10, and React. See the [product specification](../../../docs/SPEC.md), [decision log](../../../docs/DECISIONS.md), and [pilot plan](../../../docs/PILOT.md) for shift procedures, inventory ownership, pilot boundaries, and open decisions. POS synchronization, delivery, and reservations through the public website are candidates for later changes.
