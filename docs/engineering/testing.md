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

Run `dotnet test Nasiba.Inventory.Tests` from `backend/` with the SDK in `global.json`. [BranchInventoryTests](../../backend/Nasiba.Inventory.Tests/BranchInventoryTests.cs) exercise the same branch inventory instance for competing operations.

| OpenSpec capability | Covered behavior |
| --- | --- |
| `branch-offers` | Same EAN with different expiry dates, rejection of a missing expiry date, and independent batch and prepared bag counts |
| `offer-inventory` | Transfer of one available unit, rejection of a reserved unit transfer, and competing reservation and transfer of the last unit |
| `pilot-operations` | Denial of staff inventory reads, publishing, and transfer from another branch |

The inventory tests cover in-process operations. Reservation queue and handover permissions, persistence, and multi-process concurrency need verification as those components are introduced.

## Branch Publication Tests

[BranchPublicationTests](../../backend/Nasiba.Inventory.Tests/BranchPublicationTests.cs) run against a branch using a controlled clock. The fixture publishes December 2, 18:00–20:00 in Asia/Tashkent, lists 3 allocated units out of 20 and 4 prepared bags, then transfers one unit to a bag. The individual listing drops to 2, the prepared bag count stays at 4, and the bag reflects the ingredient cutoff and known allergens.

The tests also cover staff assignments, audited price and quantity edits, pausing both offer types, invalid hours, expiry and ingredient cutoffs, and the exact window end. Changing a branch window updates current eligible listings and preserves previously returned window snapshots. A paid reservation retaining its window still needs verification in the reservation workflow.

## Durable Inventory API Tests

Run the full backend suite from `backend/` with the SDK in `global.json`. Set `NASIBA_TEST_POSTGRES` to a disposable PostgreSQL server connection for a role with permission to create databases. CI uses a PostgreSQL 18 service. Each test creates a fresh database and deletes it after stopping its API hosts.

```powershell
docker run --rm -d --name nasiba-test-postgres -e POSTGRES_PASSWORD=nasiba_test_only -p 127.0.0.1:5432:5432 postgres:18
docker exec nasiba-test-postgres pg_isready
$env:NASIBA_TEST_POSTGRES = 'Host=127.0.0.1;Port=5432;Database=postgres;Username=postgres;Password=nasiba_test_only'
dotnet test --configuration Release
docker stop nasiba-test-postgres
```

Wait for PostgreSQL readiness before running the suite. [DurableInventoryTests](../../backend/Nasiba.Api.Tests/DurableInventoryTests.cs) use listening Kestrel hosts, a fixed branch clock, and signed synthetic tokens.

| Test | Observed behavior |
| --- | --- |
| `FreshMigrationAndApiRestartPreservePublishedOffers` | Migrates a fresh database, rejects invalid windows and unsafe publication, and verifies that branch hours, the dated window, two expiry batches, bag contents, allocation, and audit records survive replacing the API host. |
| `OnlyAssignedStaffCanReadOrChangeBranchInventory` | Checks unauthenticated, invalid-token, customer, unassigned staff, and operator access to staff routes. Verifies that changing a stored assignment takes effect and public offers remain accessible. |
| `StaffCanEditAndPauseBothOfferTypesWithAnAuditTrail` | Edits quantities and prices, pauses both offer types, and checks the staff audit and public listing. |
| `TwoApiInstancesRecordExactlyOneTransferOfTheLastUnit` | Waits for both API instances to reach the same database lock, then verifies one successful transfer, one conflict, zero remaining units, and one persisted allocation transfer. |

Issue #7 covers persisted reservation replay, payment and refund handling, and single handover. Pilot device evidence is tracked separately in the MVP tasks. [Inventory API contract](inventory-api.md)

## Partner Listing and Stock Workflow Evidence

This is the backend portion of [issue #5](https://github.com/sisharpchi/Nasiba/issues/5), OpenSpec task 2.3. The [durable inventory tests](../../backend/Nasiba.Api.Tests/DurableInventoryTests.cs) exercise the shared API from issue #23 with a fixed clock, synthetic staff and operator identities, and disposable PostgreSQL 18.

| Staff workflow | Observed result |
| --- | --- |
| Set the schedule for Synthetic Branch | Assigned staff set opening hours of 09:00–21:00 and pickup on 2030-12-02 from 18:00 to 20:00 in Asia/Tashkent. The API rejected a window beyond closing and a batch whose safety cutoff preceded the pickup end. |
| Publish the packaged item and bag, then adjust stock | Staff published 3 of 20 kefir units for the first expiry batch, 1 unit for a later batch with the same barcode, and 4 prepared bakery bags. After transferring one unit from the first batch, the public listing showed 2 units for that batch and 4 prepared bags. Staff inventory recorded one transfer. The listing persisted after an API restart. |
| Publish by barcode and expiry, and enforce branch access | The API kept the two expiry batches separate. A staff identity without an assignment received HTTP 403 when reading branch inventory or changing the pickup window. Catalog lookup, product registration, and the staff step of checking expiry on the package still need verification. |

On December 2, 2026, `dotnet test --configuration Release` from `backend/` with SDK 10.0.404 and `NASIBA_TEST_POSTGRES` set to the disposable server passed 17 inventory tests and 4 HTTP integration tests. Failed and skipped counts were both zero.

The staff walkthrough and its test or recording remain open. The founder and technical owner need to confirm the staff interface under [D06](../DECISIONS.md). If they select Flutter, the applicable SDK pin under D09 and the UI language under D12 must be confirmed before the first mockup. The current [HTTP contract](inventory-api.md#http-operations) accepts a barcode and expiry for batch publication. The agreed workflow still needs a supported way to look up an unknown barcode and register its product in the catalog.
