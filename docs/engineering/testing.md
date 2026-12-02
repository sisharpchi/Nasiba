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

The [Flutter workflow test](../../mobile/test/staff_workflow_test.dart) for [issue #5](https://github.com/sisharpchi/Nasiba/issues/5) drives the Uzbek-language staff screens against the shared HTTP API from #23. The [test host](../../backend/Nasiba.Api.Tests/DurableInventoryTests.cs) starts Kestrel with a fixed clock, signed synthetic identities, and disposable PostgreSQL 18. PR #26 records the earlier backend verification.

| Staff workflow | Observed result |
| --- | --- |
| Set the schedule for Synthetic Branch | Assigned staff entered opening hours of 09:00–21:00 and saw the saved pickup window of 18:00–20:00 on 2030-12-02 in Asia/Tashkent. API tests separately reject a window beyond closing or the product safety cutoff. |
| Look up and register the refrigerated product | The initial search for synthetic barcode `0123456789012` showed a catalog miss. Staff registered 500 ml kefir and found it on repeat lookup. The publish action stayed disabled until staff confirmed the expiry date from the synthetic package. |
| Publish both offers and move stock | Staff set aside 3 of 20 kefir units and posted 4 prepared bakery bags. The customer preview read the public offers endpoint and showed both quantities and the dated window. Staff moved one kefir unit into a bag. The preview then showed 2 units and 4 prepared bags. The branch inventory recorded one transfer. |
| Try to open another branch | The same staff identity was denied access to Other Synthetic Branch and could not open its stock screen. Direct API tests also deny catalog reads and writes for unassigned staff and verify that a registered product survives restart. |

Install Flutter 3.50.1 and run `flutter pub get --enforce-lockfile` in `mobile/`. Set up `NASIBA_TEST_POSTGRES` as above and add Flutter to `PATH`. From `backend/`, set `NASIBA_VERIFY_FLUTTER=1` and run `dotnet test Nasiba.Api.Tests --configuration Release --filter FullyQualifiedName~FlutterStaffWorkflowUsesTheSharedInventoryApi`. The fixture runs the two Flutter tests with coverage. The [Flutter/Dart CI job](../../.github/workflows/ci.yml) runs this check and builds the Android debug APK.

The walkthrough verifies the package confirmation interaction with synthetic data. Physical package handling and real staff sign-in are part of pilot verification.

## Reservation, Payment, and Pickup Evidence

[Issue #6](https://github.com/sisharpchi/Nasiba/issues/6) uses synthetic data and controlled time. [Issue #7](https://github.com/sisharpchi/Nasiba/issues/7) owns the reservation, payment, refund, and handover implementation. Tests of the inventory operation can run now. The remaining scenarios need production entry points and records to assert against. Use test settings for those scenarios, including a 10-minute hold, the dated 18:00–20:00 Asia/Tashkent window, and a test policy that refunds an eligible paid cancellation. Live timing and refund terms are tracked in D08 and D10.

| OpenSpec scenario | Test and observed result |
| --- | --- |
| [Two customers try to reserve the last unit](../../openspec/changes/launch-nasiba-mvp/specs/offer-inventory/spec.md#scenario-two-customers-try-to-reserve-the-last-unit) | [`TwoReservationAttemptsClaimTheLastBatchUnitOnce`](../../backend/Nasiba.Inventory.Tests/BranchInventoryTests.cs) passed. Two callers attempted to reserve the single allocated unit on the same inventory instance. One succeeded, one was rejected, and the batch ended with one reserved unit and disappeared from the public listing. Customer reservations through separate API instances still need verification. |
| [Reserve or transfer the last unit](../../openspec/changes/launch-nasiba-mvp/specs/offer-inventory/spec.md#scenario-reserve-or-transfer-the-last-unit) | [`ConcurrentReservationAndTransferCountTheLastUnitOnce`](../../backend/Nasiba.Inventory.Tests/BranchInventoryTests.cs) passed. Exactly one operation claimed the unit on a single inventory instance. |
| [Safe window closes](../../openspec/changes/launch-nasiba-mvp/specs/pilot-operations/spec.md#scenario-safe-window-closes) | [`CutoffUsesTheBranchClockAndExcludesTheEndOfTheWindow`](../../backend/Nasiba.Inventory.Tests/BranchPublicationTests.cs) passed for the stock operation. The listing was visible one second before 20:00 local time. At 20:00 it disappeared and the stock reservation was rejected. Handover at the cutoff still needs verification. |

| Pending scenario | Assertions to run when the workflow exists |
| --- | --- |
| [Mixed reservation, sold-out line, different branches or windows, and request retry](../../openspec/changes/launch-nasiba-mvp/specs/reservations/spec.md#requirement-reserve-all-selected-offers-at-one-branch) | Reserve one item and one bag for the same branch and dated window. Check both deductions, the held total, and the awaiting-payment record. On each rejection, compare both stock counts and the reservation records before and after. Replay the same request key and verify the same reservation and a single deduction. |
| [Payment hold expiry and inventory after cancellation](../../openspec/changes/launch-nasiba-mvp/specs/reservations/spec.md#requirement-show-status-and-close-expired-reservations) | Drive the clock to expiry and exercise an eligible cancellation on a separate reservation. In each case, verify the terminal state and that stock returns to sale only after an assigned staff member confirms the recheck. |
| [Verified, failed, pending, mismatched, and replayed payment](../../openspec/changes/launch-nasiba-mvp/specs/online-payments/spec.md#requirement-pay-online-after-reserving) | Submit synthetic provider events for each case. Only a verified match during the hold enables preparation. Failed and pending attempts keep the reservation awaiting payment, and a mismatched payment requires reconciliation. Repeat the confirmation for the same charge and assert one payment, one transition, and zero refunds for the replay. |
| [Late charge and distinct second charge](../../openspec/changes/launch-nasiba-mvp/specs/online-payments/spec.md#requirement-refund-late-charges-and-unfulfilled-paid-reservations) | Verify that a late successful charge leaves the order expired and creates one refund linked to that charge. In a separate case, use a different provider charge identifier for the second successful charge, preserve the first payment and order state, and verify one refund linked to the excess charge. |
| [QR at creation and after preparation](../../openspec/changes/launch-nasiba-mvp/specs/pickup/spec.md#requirement-issue-an-in-app-pickup-qr-code-at-reservation-creation) | Compare the QR and dated window before payment and after readiness, and check the status at each step. |
| [Pickup eligibility and concurrent redemption](../../openspec/changes/launch-nasiba-mvp/specs/pickup/spec.md#requirement-scan-the-customer-qr-and-hand-over-a-paid-reservation-once) | Reject unpaid, paid but unready, wrong branch, wrong date, early, exact end, and repeated scans. Accept the exact start once. Submit two attempts from independent assigned staff clients and check one handover and unchanged payment records. |
| [Customer permissions](../../openspec/changes/launch-nasiba-mvp/specs/pilot-operations/spec.md#scenario-open-another-customers-reservation) and [customer cancellation](../../openspec/changes/launch-nasiba-mvp/specs/reservations/spec.md#requirement-let-a-customer-cancel-an-eligible-reservation) | Deny details, QR, and cancellation to another customer without leaking data or changing state. Check the owner's cancellation preview, confirm an eligible cancellation, verify the refund status and single refund on replay, then exercise a confirmation after crossing the cutoff with a separate reservation. |

PostgreSQL reservation and redemption concurrency, real provider integration, and installed-device coverage remain open. The device journey is tracked in #9.
