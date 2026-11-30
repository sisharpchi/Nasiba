# Launch the Nasiba MVP

## Why

Customers who find a discounted offer nearby need to know the availability and pickup terms before leaving for the branch. Branch staff need to prepare confirmed reservations and keep track of quantities during their shift.

## What Changes

- Pilot Individual Items and Surprise Bag offers in one area.
- Provide a customer list and map, reservations, status, and pickup codes in Flutter/Dart.
- Enforce branch, offer, allocation, reservation, and handover rules through .NET 10.
- Let branch staff manage offers and sales during their shift. Payment at the register is proposed for the pilot.
- Provide a public React landing page and a partner contact channel.

## Capabilities

### New Capabilities

- `nearby-discovery` — nearby offers, location, list and map, and offer details.
- `branch-offers` — branches, product batch offers, and Surprise Bag offers.
- `offer-inventory` — physical allocation, shared inventory, and concurrent reservations.
- `reservations` — single-branch reservations, status, ready notifications, and cancellation.
- `pickup` — branch confirmation, one-time codes, and handover at the register.
- `pilot-operations` — permissions, quality incidents, records, and metrics.
- `public-landing` — project introduction, both offer types, coverage, available links, and partner call to action.

### Modified Capabilities

None. This is the first change.

## Impact

This change covers Flutter/Dart, .NET 10, and React. See the [product specification](../../../docs/SPEC.md), [decision log](../../../docs/DECISIONS.md), and [pilot plan](../../../docs/PILOT.md) for shift procedures, inventory ownership, pilot boundaries, and open decisions. Online payments, POS synchronization, delivery, and reservations through the public website are candidates for later changes.
