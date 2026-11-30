# Nasiba MVP Tasks

Record GitHub issue numbers when the issues are created. G identifies an internal task group until then.

## 1. G1 · Development Environment and Verification — Codex / technical owner

- [ ] 1.1 Record Flutter/Dart, .NET 10, React, and CI versions and local test commands when the relevant work starts. Evidence: approved toolchain list.
- [ ] 1.2 Once the initial project entry points exist, run OpenSpec, formatting and analysis, build, and tests in GitHub Actions. Evidence: PR checks. Depends on 1.1.

## 2. G2 · Branches, Offers, and Inventory Allocation — backend / partner workflow

- [ ] 2.1 Test batches, bags, branch permissions, and transfers of shared units. Coverage: branch-offers, offer-inventory, and pilot-operations.
- [ ] 2.2 Implement branch setup and publishing, editing, and pausing both offer types. Evidence: 20 total units with 3 allocated, 4 bags, separate expiry dates, and a transfer that reduces the individual allocation from 3 to 2.
- [ ] 2.3 Verify the partner listing and inventory update screen or other surface agreed in D06. Evidence: refrigerated allocation, cross-branch access denial, and adding an unknown barcode to the catalog. Depends on 2.2 and D06.

## 3. G3 · Reservations and Pickup — backend / mobile

- [ ] 3.1 Test reserved inventory, mixed reservations, retries, concurrent operations, timing, and pickup codes. Coverage: offer-inventory, reservations, and pickup. Depends on G2.
- [ ] 3.2 Implement reservations, confirmation, safe cancellation, notifications, prices, and handover at the register. Evidence: acceptance scenarios, receipt reconciliation after a connection drop, and rejection of duplicate handovers. Depends on applicable parts of D08 and D10.

## 4. G4 · Mobile Customer Journey — Flutter/Dart

- [ ] 4.1 Test list and map, area selection, filters, offer details, and location permissions. Coverage: nearby-discovery. Depends on G2 data and the map decision in D09.
- [ ] 4.2 Show both offer types, single-branch reservations, and pickup states on a device. Evidence: Flutter tests and working journeys for both offer types. Depends on G3.

## 5. G5 · Public Landing Page — React / copy

- [ ] 5.1 Review mobile and desktop mockups, copy for both offer types, pilot status, and the partner call to action. Coverage: public-landing.
- [ ] 5.2 Build the page and verify keyboard access, screen sizes, and the live call-to-action destination in a browser. Public launch depends on D11 and confirmed coverage.

## 6. G6 · Pilot Shift and Outcome — founder / pilot operator

- [ ] 6.1 Confirm partner terms, storage, allergen procedures, fiscal sales, and complaint handling. Evidence: [pilot plan](../../../docs/PILOT.md), [partner terms](../../../docs/partner-terms.md), and decision entries.
- [ ] 6.2 Verify both offer types during a real trial shift. Coverage: ready reservations, missed pickups, safety suspension, cross-branch access, and incident reporting. Depends on G2–G4.
- [ ] 6.3 Use pilot metrics and field findings to decide whether to continue. Evidence: counts and rates, the branch procedure that worked, and the rationale for the next change.
