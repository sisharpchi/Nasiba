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

[ReservationWorkflowTests](../../backend/Nasiba.Api.Tests/ReservationWorkflowTests.cs) run through listening Kestrel hosts and PostgreSQL 18 with a controlled clock, signed synthetic identities, a 10-minute hold, and a full refund intent for eligible paid cancellation. From `backend/`, set `NASIBA_TEST_POSTGRES` as above and run `dotnet test Nasiba.Api.Tests --configuration Release --filter FullyQualifiedName~ReservationWorkflowTests`. The original 12 cases and the two added Click and hold-cutoff cases passed.

| OpenSpec scenario | Test and observed result |
| --- | --- |
| [Last-unit contention](../../openspec/changes/launch-nasiba-mvp/specs/offer-inventory/spec.md#scenario-two-customers-try-to-reserve-the-last-unit) | `TwoApiInstancesCreateOnlyOneReservationForTheLastUnit` and the in-process `TwoReservationAttemptsClaimTheLastBatchUnitOnce` observed one success and one rejection. The HTTP requests waited on the same PostgreSQL row before competing. |
| [Reservation atomicity, branch and window boundaries, and request replay](../../openspec/changes/launch-nasiba-mvp/specs/reservations/spec.md#requirement-reserve-all-selected-offers-at-one-branch) | `MixedReservationRejectsInvalidSelectionsWithoutStockLossAndReplaysAfterRestart` created one item-and-bag reservation, held the combined price, rejected sold-out, cross-branch and cross-window selections, and replayed the same order after restart without another deduction. |
| [Stock after cancellation and hold expiry](../../openspec/changes/launch-nasiba-mvp/specs/reservations/spec.md#requirement-show-status-and-close-expired-reservations) | Both cases of `CancelledOrExpiredStockWaitsForStaffRecheck` kept the item and bag off sale until assigned staff confirmed the recheck. Replaying the recheck did not add stock. |
| [Verified, pending, failed, mismatched and repeated payments](../../openspec/changes/launch-nasiba-mvp/specs/online-payments/spec.md#requirement-pay-online-after-reserving) and [late and distinct duplicate charges](../../openspec/changes/launch-nasiba-mvp/specs/online-payments/spec.md#requirement-refund-late-charges-and-unfulfilled-paid-reservations) | `ProviderEventsKeepOnePaymentPerChargeAndRefundLateAndDistinctExtraCharges` verified order, payment, and refund records. A repeated confirmation preserved one accepted charge, a distinct extra charge created its own refund, and a late verified charge left the reservation expired and entered refund handling. Replaying the late event on another API host preserved its refund record. |
| [QR reuse](../../openspec/changes/launch-nasiba-mvp/specs/pickup/spec.md#requirement-issue-an-in-app-pickup-qr-code-at-reservation-creation) and [pickup boundaries and replay](../../openspec/changes/launch-nasiba-mvp/specs/pickup/spec.md#requirement-scan-the-customer-qr-and-hand-over-a-paid-reservation-once) | `PickupReusesQrEnforcesBoundariesAndRecordsOneHandoverAcrossApiInstances` observed the same token before payment and after readiness. Staff could scan at the original start after a schedule edit. Unpaid, unready, wrong-branch, wrong-date, early, exact-end and repeated scans were rejected. Two staff clients reached the same lock, one handover succeeded, and a subsequent API host rejected another redemption. `AssignedShiftLeadReconcilesOneHandoverAfterConnectivityLoss` preserved one reconciled handover across replay. |
| [Customer ownership](../../openspec/changes/launch-nasiba-mvp/specs/pilot-operations/spec.md#scenario-open-another-customers-reservation) and [cancellation](../../openspec/changes/launch-nasiba-mvp/specs/reservations/spec.md#requirement-let-a-customer-cancel-an-eligible-reservation) | `OwnershipCancellationCutoffAndRefundReplayUseServerState` denied another customer details, QR, preview and confirmation. The owner saw the expected refund, confirmed one cancellation with one pending refund, and was refused on a different order after crossing the previewed cutoff. |
| [Unsafe suspension](../../openspec/changes/launch-nasiba-mvp/specs/pilot-operations/spec.md#scenario-damaged-packaging) and [safe cutoff](../../openspec/changes/launch-nasiba-mvp/specs/pilot-operations/spec.md#scenario-safe-window-closes) | `UnsafeIngredientCancelsTheWholePaidReservationAndRecordsItsRefundAndReason` paused unsafe stock and its dependent bag, cancelled the whole paid order, and recorded one refund intent and the incident. Ready and cancellation notices were persisted and readable only by the reservation owner. `PreparationStartAndPickupEndSeparateUnpreparedBranchFailureFromReadyNoShow` recorded a ready no-show separately from an unprepared order with refund handling. |
| Sales pause and transferred stock | `SalesPauseKeepsExistingPickupValidAndLastBagConsumesTransferredStock` verified that an existing reservation can still be picked up after a sales pause. Collection cleared the ingredient transfer when the final bag left and allowed a subsequent physical stock correction. |
| Synthetic provider boundary | `SyntheticPaymentRouteRequiresTestHostAndProviderRole` verified that customers cannot submit provider events and that the endpoint is absent in the production environment. |

`ClickCheckoutAndCallbacksAreBoundToTheReservationAndReplayAfterRestart` exercises Click checkout ownership, signed Prepare and Complete requests, rejection of the wrong amount or preparation, retry after failure, replay, late payment and a separate extra charge. `HoldStopsAtTheStartOfThePickupWindow` verifies that the hold ends at pickup start even when fewer than 10 minutes remain.

Live Click payment and refund execution, Flutter notification presentation, and Flutter QR display and scanning remain part of #7 and #9. No physical-device or live-provider evidence was collected for these tests.
## Customer discovery

The Flutter customer entry point loads `GET /api/v1/offers` without a staff token. Its manual area field matches published branch names and addresses. The public API currently supplies branch addresses rather than a separate district catalog.

| Scenario | Evidence |
| --- | --- |
| Both offer types and manual area search | The Flutter fixture publishes 3 kefir units and 4 bags, moves one kefir unit into bag allocation, then opens the customer view against the same PostgreSQL-backed API. Searching Chilonzor shows 2 kefir units and 4 bags. |
| Packaged item and bag details | The shared API fixture verifies kefir size, expiry, branch address, and dated pickup window. Widget coverage verifies bag category, quantity, price, variable contents, allergens, address, and pickup window. |
| Filters and service states | Widget coverage exercises manual area, offer type and category filters, loading, empty results, failed refresh with the previous address visible, quantity changes, and an offer removed during refresh. |

The D09 provider selection is needed for pins and directions. Installed-device location permission denial and behavior with an unavailable map remain pending.

## Flutter Reservation and Pickup

The debug customer entry point accepts a synthetic customer token. A mixed basket holds items from the same branch and dated pickup window. After an ambiguous request failure, retrying the open reservation screen reuses the original request ID. Reopening an order from the discovery header accepts the branch and reservation references. The scoped staff entry point adds the preparation queue, readiness and camera-assisted pickup.

- Flutter widget coverage verifies a mixed request, same-ID retry, pending and failed payments, original pickup window, a stable rendered QR while unpaid, paid and ready, the ready notice, cancellation preview, and a pending refund. The staff test injects a synthetic scan result and verifies server rejection, goods confirmation, and one recorded handover. The staff queue test also confirms branch cancellation and return to sale only after the goods check dialog. The PostgreSQL replay check verifies that a second scan reports the collected state.
- The .NET 10 suite verifies actual PostgreSQL reservation, payment callbacks, authorization, time boundaries, unsafe-offer notices and refunds, and collection and replay. Refunds remain intents until an approved Click merchant rehearsal.
- The widget tests drive the screen and HTTP client against simulated responses. The two-device check covers camera permissions and scanning the customer screen. Pilot sign-in and a supported deletion route remain D09 decisions.
