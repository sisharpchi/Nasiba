# Testing and Acceptance

Link every OpenSpec scenario to an automated test or a recorded manual check. Automate inventory, reservation, payment, refund, pickup QR, and cutoff rules. Use cases such as 3 kefir units, 4 bags, and a fixed timestamp in test data. Use controlled time for scenarios involving opening hours.

| Area | Required evidence |
| --- | --- |
| Backend | Concurrent attempts to reserve the last unit, all-or-nothing reservation of multiple lines, request retry, allocation shared between offer types, branch permissions, duplicate or late payment confirmations, refund reconciliation, dated pickup windows, cutoff, and repeated handover |
| Flutter | Both card types and filters, location denied, price and stock changes, payment status, dated pickup windows, QR visibility from reservation creation and the same QR through payment and readiness, connection loss, small screens, and long text |
| Partner shift | Staff publish both offer types, scan the QR from the customer's phone and hand over a paid, ready reservation, pause an unsafe batch, and cannot see another branch's reservations |
| React | Mobile and desktop widths, both offer types, keyboard access and focus, live call to action, and no download link until one is available |
| Pilot | Packages, storage, online payment and receipt, refund, readiness for the displayed pickup window, delays, missed pickups, and the quality incident procedure during a trial shift |

Record the commands, results, and limitations in the PR. Run concurrent reservation tests in an environment that exercises shared inventory state. In a two-device test, open the reservation QR on the customer device and scan it on the staff device. Verify that unpaid and unready scans are rejected and that a collected reservation cannot be redeemed again.

## Branch Inventory Tests

Run `dotnet test` from `backend/` with the SDK in `global.json`. [BranchInventoryTests](../../backend/Nasiba.Inventory.Tests/BranchInventoryTests.cs) exercise the same branch inventory instance for competing operations.

| OpenSpec capability | Covered behavior |
| --- | --- |
| `branch-offers` | Same EAN with different expiry dates, rejection of a missing expiry date, and independent batch and prepared bag counts |
| `offer-inventory` | Transfer of one available unit, rejection of a reserved unit transfer, and competing reservation and transfer of the last unit |
| `pilot-operations` | Denial of staff inventory reads, publishing, and transfer from another branch |

The inventory tests cover in-process operations. Reservation queue and handover permissions, persistence, and multi-process concurrency need verification as those components are introduced.

## Branch Publication Tests

[BranchPublicationTests](../../backend/Nasiba.Inventory.Tests/BranchPublicationTests.cs) run against a branch using a controlled clock. The fixture publishes December 2, 18:00–20:00 in Asia/Tashkent, lists 3 allocated units out of 20 and 4 prepared bags, then transfers one unit to a bag. The individual listing drops to 2, the prepared bag count stays at 4, and the bag reflects the ingredient cutoff and known allergens.

The tests also cover staff assignments, audited price and quantity edits, pausing both offer types, invalid hours, expiry and ingredient cutoffs, and the exact window end. Changing a branch window updates current eligible listings and preserves previously returned window snapshots. A paid reservation retaining its window still needs verification in the reservation workflow.
