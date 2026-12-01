# Nasiba MVP Tasks

G identifies an OpenSpec task group. Each numbered task links to its GitHub issue.

## 1. G1 · Development Environment and Verification — Codex / technical owner

- [x] 1.1 [#1](https://github.com/sisharpchi/Nasiba/issues/1) — Record Flutter/Dart, .NET 10, React, and CI versions and local test commands when the relevant work starts. Evidence: [development toolchain and local verification](../../../docs/engineering/tooling.md#development-toolchain).
- [ ] 1.2 [#2](https://github.com/sisharpchi/Nasiba/issues/2) — Run OpenSpec strict validation in GitHub Actions on PRs and `main`. Add separate Flutter/Dart, .NET 10, and React checks when their initial projects and test commands exist, covering formatting, analysis or lint, build, and tests. Evidence: passing PR runs and recorded job names for all four checks. The application jobs depend on 1.1.

## 2. G2 · Branches, Offers, and Inventory Allocation — backend / partner workflow

- [x] 2.1 [#3](https://github.com/sisharpchi/Nasiba/issues/3) — Test batches, bags, branch permissions, and transfers of shared units. Coverage: [branch-offers, offer-inventory, and pilot-operations](../../../docs/engineering/testing.md#branch-inventory-tests).
- [x] 2.2 [#4](https://github.com/sisharpchi/Nasiba/issues/4) — Implement branch setup, daily pickup scheduling, and publishing, editing, and pausing both offer types. [Evidence](../../../docs/engineering/testing.md#branch-publication-tests): 20 total units with 3 allocated, 4 bags, separate expiry dates, and a transfer that reduces the individual allocation from 3 to 2.
- [ ] 2.3 [#5](https://github.com/sisharpchi/Nasiba/issues/5) — Verify the partner listing and inventory update screen or other surface agreed in D06. Evidence: refrigerated allocation, cross-branch access denial, and adding an unknown barcode to the catalog, and staff publishing a dated pickup window. Depends on 2.2 and D06.

## 3. G3 · Reservations, Online Payments, and Pickup — backend / mobile

- [ ] 3.1 [#6](https://github.com/sisharpchi/Nasiba/issues/6) — Test reserved inventory, mixed reservations, payment retries and callbacks, concurrent operations, exact pickup windows, and pickup QR generation, scanning, and redemption. Coverage: offer-inventory, reservations, online-payments, and pickup. Depends on G2.
- [ ] 3.2 [#7](https://github.com/sisharpchi/Nasiba/issues/7) — Implement reservation holds, online payments, preparation, notifications, QR issuance and staff scan verification, expired hold handling, and refunds. Evidence: payment success, failure and late confirmation, one payment under duplicate delivery, and rejection of unpaid, unready, repeated, and out-of-window scans. Depends on applicable parts of D08 and D10.

## 4. G4 · Mobile Customer Journey — Flutter/Dart

- [ ] 4.1 [#8](https://github.com/sisharpchi/Nasiba/issues/8) — Test list and map, area selection, filters, offer details, and location permissions. Coverage: nearby-discovery. Depends on G2 data and the map decision in D09.
- [ ] 4.2 [#9](https://github.com/sisharpchi/Nasiba/issues/9) — Show both offer types, single-branch reservations, online payment, dated pickup windows, and the in-app QR screen on a customer device. Verify scanning from a staff device. Evidence: Flutter tests and working journeys for both offer types. Depends on G3.

## 5. G5 · Public Landing Page — React / copy

- [ ] 5.1 [#10](https://github.com/sisharpchi/Nasiba/issues/10) — Review mobile and desktop mockups, copy for both offer types, pilot status, and the partner call to action. Coverage: public-landing.
- [ ] 5.2 [#11](https://github.com/sisharpchi/Nasiba/issues/11) — Build the page and verify keyboard access, screen sizes, and the live call-to-action destination in a browser. Public launch depends on D11 and confirmed coverage.

## 6. G6 · Pilot Shift and Outcome — founder / pilot operator

- [ ] 6.1 [#12](https://github.com/sisharpchi/Nasiba/issues/12) — Confirm partner terms, storage, allergen procedures, online payments and refunds, dated pickup windows, fiscal receipts, and complaint handling. Evidence: [pilot plan](../../../docs/PILOT.md), [partner terms](../../../docs/partner-terms.md), and decision entries.
- [ ] 6.2 [#13](https://github.com/sisharpchi/Nasiba/issues/13) — Verify both offer types during a real trial shift. Coverage: ready reservations, customer-to-staff QR scanning, missed pickups, safety suspension, cross-branch access, and incident reporting. Depends on G2–G4.
- [ ] 6.3 [#14](https://github.com/sisharpchi/Nasiba/issues/14) — Use pilot metrics and field findings to decide whether to continue. Evidence: counts and rates, the branch procedure that worked, and the rationale for the next change.
