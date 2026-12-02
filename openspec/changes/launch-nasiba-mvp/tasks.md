# Nasiba MVP Tasks

Select the lowest-numbered open issue whose prerequisites are satisfied. If a decision, another issue or real pilot evidence is missing, record the missing input and owner in the issue and continue to the next eligible task. Revisit it when the input arrives. Issue #2 tracks checks across scaffolds and can advance in separate PRs.

Use the [product rules](../../../docs/SPEC.md), [decision log](../../../docs/DECISIONS.md) and the [scenarios in this change](specs/). The [marketplace study](../../../docs/research/marketplace-reference.md) informs discovery, layouts and shift design. Its commercial examples and prototype suggestions require the relevant founder or pilot decision before adoption.

Follow the [delivery workflow](../../../docs/engineering/git-and-releases.md). Use the issue's suggested branch from current `main`. Link partial work with `Refs #N`. Use `Closes #N` and tick the task in the completing PR once all criteria have evidence. Report commands, observed results and outstanding device or field checks. After green CI and resolved reviews, squash-merge, verify issue closure and remote branch deletion, and update local `main`.

## 1. G1 · Development environment and CI

- [x] 1.1 [#1](https://github.com/sisharpchi/Nasiba/issues/1) — Record the development toolchain.
  - **Owner** — Technical owner / Codex.
  - **Prerequisites** — No prior issue. Record each application pin when its scaffold lands.
  - Record the selected stack, available SDK versions, CI versions and outstanding version choices.
  - Document reproducible local formatting, analysis, build and test commands for each stack.
  - **Evidence** — [Toolchain record](https://github.com/sisharpchi/Nasiba/blob/main/docs/engineering/tooling.md#development-toolchain) and [PR #18](https://github.com/sisharpchi/Nasiba/pull/18).

- [x] 1.2 [#2](https://github.com/sisharpchi/Nasiba/issues/2) — Verify all four CI jobs.
  - **Owner** — Technical owner / Codex.
  - **Prerequisites** — #1 for application toolchains. Add each application job with its first runnable project. A scaffold PR can reference this issue while the other scaffold is pending.
  - Run pinned OpenSpec 2.2.0 strict validation on PRs and pushes to main.
  - Restore .NET 10, verify formatting, build Release and run the available unit and integration tests as they land.
  - For Flutter/Dart, use locked dependencies, formatting, generated-output checks where applicable, analysis, coverage tests and an Android debug build.
  - For React, use a frozen install, lint, applicable formatting and type checks, tests, a production build and a browser smoke test. Record each exact job name and a passing PR run.
  - **Evidence** — [OpenSpec run](https://github.com/sisharpchi/Nasiba/actions/runs/46503088832) and [.NET 10 job](https://github.com/sisharpchi/Nasiba/actions/runs/46616679642/job/142535486170) passed. The first passing [Flutter/Dart job](https://github.com/sisharpchi/Nasiba/actions/runs/46836254018/job/143307950290) ran on [PR #27](https://github.com/sisharpchi/Nasiba/pull/27), including locked dependencies, localization generation, formatting, analysis, coverage against the shared API, and the Android debug build. The first passing [React job](https://github.com/sisharpchi/Nasiba/actions/runs/46887890428/job/143483767885) ran on [PR #36](https://github.com/sisharpchi/Nasiba/pull/36), including a frozen install, lint, formatting, type checks, component tests, production build, and Chromium smoke checks at 390 px and 1440 px.

## 2. G2 · Branches, offers and inventory

- [x] 2.1 [#3](https://github.com/sisharpchi/Nasiba/issues/3) — Test branch inventory and shared units.
  - **Owner** — Backend / partner workflow.
  - **Prerequisites** — No prior issue. Use synthetic fixtures in the backend test project.
  - Separate batches with the same EAN and different expiry dates, count prepared bags independently and deny access from another branch.
  - Move one available unit into a bag and verify the individual allocation falls by one. Deny a transfer of a reserved unit.
  - Race a reservation against a transfer for the last unit. Assert exactly one operation claims it.
  - **Evidence** — [PR #19](https://github.com/sisharpchi/Nasiba/pull/19) and the [inventory tests](https://github.com/sisharpchi/Nasiba/blob/main/docs/engineering/testing.md#branch-inventory-tests) cover the in-process inventory scenarios.

- [x] 2.2 [#4](https://github.com/sisharpchi/Nasiba/issues/4) — Publish and maintain both offer types.
  - **Owner** — Backend / partner workflow.
  - **Prerequisites** — #3 provides the inventory tests.
  - Assigned staff list, edit and pause both offer types. Preserve separate expiry dates for batches with the same EAN.
  - Publish the branch-local pickup date, start and end times. Reject windows beyond opening hours or the safe cutoff.
  - In the 20-unit fixture, publish 3 allocated units and 4 prepared bags. Transfer one available unit and verify 2 individual units remain.
  - **Evidence** — [PR #20](https://github.com/sisharpchi/Nasiba/pull/20) and the [publication tests](https://github.com/sisharpchi/Nasiba/blob/main/docs/engineering/testing.md#branch-publication-tests) record 17 passing backend tests at merge.

- [x] 2.3 [#5](https://github.com/sisharpchi/Nasiba/issues/5) — Verify the staff listing and stock workflow.
  - **Owner** — Partner workflow / backend.
  - **Prerequisites** — #4 supplies branch publishing. #23 supplies the shared API for the integrated workflow check. The founder and technical owner confirm the staff surface under D06. If it uses Flutter, confirm the applicable D09 SDK pin and D12 UI language for the first mockup.
  - Through the agreed staff surface, set the branch-local date and pickup interval, publish a refrigerated item and a bag, adjust stock and inspect the resulting customer-facing quantities.
  - Enter an unknown barcode, add the product to the catalog, verify the package expiry and publish its batch. Deny access to another branch’s stock.
  - Record the staff steps and outcomes using synthetic data, including the branch, window and resulting allocations.
  - **Evidence** — The [Flutter workflow check](../../../docs/engineering/testing.md#partner-listing-and-stock-workflow-evidence) runs the agreed staff UI against the shared API and records the synthetic branch, package expiry confirmation, pickup window, public quantities, and wrong-branch denial.

- [x] 2.4 [#23](https://github.com/sisharpchi/Nasiba/issues/23) — Add the durable backend API and shared inventory storage.
  - **Owner** — Backend / technical owner.
  - **Prerequisites** — #4 supplies branch, offer and allocation behavior.
  - Document the public offer and assigned-staff HTTP operations. Run authorization checks with synthetic identities.
  - Apply versioned migrations and verify that branches, offers, windows and quantities survive restart. Run two API instances against one database and verify that two operations cannot claim the same last unit.
  - Record transaction and migration conventions and apply them to the reservation and payment records in #7.
  - **Evidence** — [HTTP contracts and #7 transaction conventions](../../../docs/engineering/inventory-api.md), [initial migration](../../../backend/Nasiba.Api/Migrations/001_branch_inventory.sql) and [PostgreSQL verification](../../../docs/engineering/testing.md#durable-inventory-api-tests). The four HTTP integration tests passed, including fresh migration, restart, assigned-staff access and contention across two API instances.

## 3. G3 · Reservations, payments and pickup

- [x] 3.1 [#6](https://github.com/sisharpchi/Nasiba/issues/6) — Test reservation, payment and pickup rules.
  - **Owner** — Backend / mobile.
  - **Prerequisites** — #3, #4 and #5 as specified by G2. Use controlled time, synthetic amounts and provider events for test cases.
  - Test a mixed same-branch, same-window order, all-or-nothing failure, different branches or windows, request retry and competing attempts for the last unit. On cancellation or hold expiry, require staff to recheck stock before resale.
  - Test verified, failed, pending, mismatched, duplicate and late payment. Distinguish a repeated callback from a second charge. Assert the resulting order, payment and refund records.
  - Check QR creation before payment and reuse after preparation. Reject unpaid, unready, wrong-branch, wrong-date, early, end-time and repeated scans. Include an eligible start-time scan and concurrent attempts on two staff devices or equivalent concurrent clients.
  - Verify that customer A cannot read, obtain the QR for, or cancel customer B's reservation. Exercise eligible cancellation, replay, a cutoff passed during confirmation, and refund status under a test policy.
  - **Evidence** — [Reservation, payment, and pickup evidence](../../../docs/engineering/testing.md#reservation-payment-and-pickup-evidence) records signed HTTP tests against PostgreSQL for the reservation, payment, refund, cancellation, and pickup scenarios. The tests include two API instances and synthetic provider events. Live provider and physical device coverage is tracked in #7 and #9.

- [ ] 3.2 [#7](https://github.com/sisharpchi/Nasiba/issues/7) — Implement reservation through staff handover.
  - **Owner** — Backend / mobile.
  - **Prerequisites** — #23 supplies shared storage. Build the backend workflow alongside the #6 acceptance tests using synthetic settings, as approved by the founder. Use the approved first-MVP timing and cancellation under D08, in-app notifications under D09, and Click and the refund rules under D10. Before live operation, confirm the branch procedure, Click merchant configuration and refund execution with the founder and partner.
  - Hold stock and price atomically and create the in-app QR at reservation. Accept verified payment of the held amount during the hold before allowing preparation. Show the original pickup window and issue the ready notification.
  - Handle failed attempts, expiry and payment retries. Reconcile mismatched amounts. Track refunds separately for late or distinct duplicate charges and branch-cancelled paid orders.
  - Enforce customer ownership for reservation details, QR and cancellation. Evaluate D08 and D10 at cancellation confirmation and persist the outcome and any refund once.
  - Verify reservation, payment, refund and handover durability and replay behavior across API restarts using the database introduced in #23.
  - Authorize the assigned staff member, scan the same QR, check goods and recheck eligibility at handover within the dated window, including the start and excluding the end. Record collection once. Exercise reconciliation after a valid handover loses connectivity.
  - Suspend an unsafe offer, cancel the whole affected active reservation, notify the customer and handle the paid refund. Distinguish a ready no-show from branch failure to prepare.
  - **Evidence** — [Reservation API contract](../../../docs/engineering/reservation-api.md) and [backend verification](../../../docs/engineering/testing.md#reservation-payment-and-pickup-evidence). The Click Shop adapter has synthetic HTTP coverage. [Flutter synthetic verification](../../../docs/engineering/testing.md#flutter-reservation-and-pickup) covers reservation, in-app notices, QR rendering, and the scan-to-handover UI. Live Click checkout and refund execution, production sign-in, and physical camera evidence remain open.

## 4. G4 · Mobile discovery and collection

- [ ] 4.1 [#8](https://github.com/sisharpchi/Nasiba/issues/8) — Test nearby discovery and offer details.
  - **Owner** — Flutter/Dart.
  - **Prerequisites** — #4 supplies branch fixtures. Validate live discovery against the shared API from #23. Confirm the D09 map choice and the Flutter SDK for the runnable project. Confirm D12 before the first UI mockups.
  - Show both offer types and their quantities for one branch in the list and on the map. Check area selection and type and category filters. With location denied, selecting the area manually still finds its offers.
  - For a packaged item show size, price, expiry and units. For a bag show category, count, variable contents and available allergen information. Both show the address, directions and exact pickup date and interval.
  - Exercise loading, empty results, offline and changed availability. Verify that the list and address remain usable when the map is unavailable.
  - **Evidence** — [Discovery verification](../../../docs/engineering/testing.md#customer-discovery) covers the map-independent Flutter path and shared PostgreSQL-backed API. The D09 map and directions choice, map fallback, and installed-device location permission checks remain open.

- [ ] 4.2 [#9](https://github.com/sisharpchi/Nasiba/issues/9) — Verify the customer and staff device journey.
  - **Owner** — Flutter/Dart.
  - **Prerequisites** — #7 and #8. Confirm applicable D09 sign-in, directions and notifications plus D12 for the UI.
  - On a customer device, find and reserve each offer type. Exercise a mixed order at one branch and window. Check quantities, total, address and original dated window before pickup.
  - Show the same QR at creation, after payment and when ready. Show distinct next actions for awaiting payment, payment pending or failed, paid and ready. Exercise reopening after connection loss.
  - On the customer device, verify denial of access to another customer's reservation and QR. For the owner's reservation, show cancellation eligibility and payment impact before confirming, then display the outcome and applicable refund status. Expose the agreed data request route in the app.
  - Scan from a second staff device. Reject unpaid, unready, wrong-branch, out-of-window and already collected orders. Complete a paid, ready handover once.
  - **Evidence** — Attach Flutter test results and redacted two-device evidence with build, device details and observed outcomes for both offer types.

## 5. G5 · Public landing page

- [ ] 5.1 [#10](https://github.com/sisharpchi/Nasiba/issues/10) — Review the public landing page mockups.
  - **Owner** — React / copy.
  - **Prerequisites** — No prior issue. Founder confirms D12 before mockups, pilot status and permissible coverage under D05/D07, and the D11 partner contact before approving the copy.
  - Review phone and desktop layouts with two labeled examples. Show package size and expiry for an Individual Item and variable contents for a Surprise Bag.
  - Show how to find food, reserve, pay online and collect after readiness in the published window using the in-app QR. Review the pilot status, coverage and partner action.
  - Record the approved copy and mockup links against public-landing. Show pilot status when a verified app download destination is unavailable.
  - **Evidence** — [Mobile and desktop mockups with proposed copy](../../../docs/design/landing/README.md) were approved on December 2, 2026 for implementation with the preparation status. Confirmed pilot coverage and a Nasiba-owned partner contact remain open.

- [ ] 5.2 [#11](https://github.com/sisharpchi/Nasiba/issues/11) — Build and verify the public React page.
  - **Owner** — React / copy.
  - **Prerequisites** — #10 supplies approved copy and layouts. Confirm the applicable D09 React toolchain for the scaffold. Public release requires D11, confirmed coverage and founder approval.
  - Implement the approved page for both offer types and the reserve, pay and pickup sequence. Open the partner action and confirm it reaches the agreed destination.
  - Verify phone and desktop layouts, keyboard navigation, visible focus, text contrast and descriptive links. Check a pending release shows its status and a released app links to the verified store destination.
  - Add the React CI job with this scaffold if it is the first runnable React project. Record the passing job under #2.
  - **Evidence** — [React implementation and verification commands](../../../landing/README.md) cover both offer types, mobile and desktop layouts, accessibility, and pending and configured download states. Confirm the live partner destination and public coverage before publication.

## 6. G6 · Pilot readiness and results

- [ ] 6.1 [#12](https://github.com/sisharpchi/Nasiba/issues/12) — Confirm readiness for closed pilot sales.
  - **Owner** — Founder / pilot operator.
  - **Prerequisites** — No prior issue. The founder, operator and participating branch confirm D05, D07, D08 and D10 before sales.
  - Record participating branches, responsible shift roles, opening hours, dated windows, product categories, safe storage, allergen procedures and the complaint route.
  - Agree on the payment provider, hold and preparation deadlines, cancellations and missed pickups, refund operations, fiscal receipts, commercial terms and settlement.
  - Confirm the D09 pilot platform and distribution route, and record the approved build, access instructions, deletion request route, identity verification, retention exceptions and responsible role before sales.
  - Record the dated outcome in the pilot plan, partner terms and decision log. Keep personal data, credentials and private agreements out of public evidence.
  - **Evidence** — Link the confirmed operating procedure and a redacted record of partner and founder agreement. Identify each outstanding item and its owner.

- [ ] 6.2 [#13](https://github.com/sisharpchi/Nasiba/issues/13) — Run a real two-offer trial shift.
  - **Owner** — Founder / pilot operator.
  - **Prerequisites** — #5, #7, #9 and #12. The operator needs a participating branch, staff and a real scheduled shift.
  - During the shift, publish both offer types, reserve, pay, prepare and hand over against a customer-device QR scanned by assigned staff in the confirmed window.
  - Exercise missed pickup, rehearse an unsafe-offer suspension, check wrong-branch denial and record incident handling. Verify payment, refund handling and stock recheck using safe rehearsal cases.
  - Record installation of the approved build on customer and staff devices, verify their roles and link the synthetic account deletion rehearsal and communicated outcome before closed pilot sales.
  - Record anonymized counts for each offer type, shift workload, expected and observed outcomes, unresolved incidents and their owners.
  - **Evidence** — Attach a dated, redacted shift report and recorded outcomes. Automated tests support the rehearsal. Closure requires observations from a real branch shift.

- [ ] 6.3 [#14](https://github.com/sisharpchi/Nasiba/issues/14) — Decide whether to improve, expand or stop.
  - **Owner** — Founder / pilot operator.
  - **Prerequisites** — #13 plus comparable baseline and pilot observations. The founder owns the outcome.
  - Report counts and denominators by branch and offer type for stock or price errors and pickup completion. Separate branch cancellations and customer no-shows.
  - Compare publication time, order value, branch net recovery and platform revenue less actual variable costs against the baseline and proposed pilot targets. Record uncertainty when counts are small.
  - Identify the branch procedure that worked, record the founder’s decision and rationale and link the resulting change or stop decision.
  - **Evidence** — Link a redacted pilot report with the comparison period, metrics and dated founder decision.
