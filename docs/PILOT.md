# Pilot Plan

## Preparation

Proposed scope: 3–5 branches in one area of Tashkent. Recruit partners that can test both offer types, such as a minimarket offering kefir and a bakery offering Surprise Bags. If a branch offers both, test moving an available unit from an individual offer into a bag during a shift.

1. For one week, record each branch's usual discounts, supplier returns or write-offs, and staff time per shift.
2. Agree with partners on offer categories, safe storage and allergens, prices, online payments and receipts, opening hours, dated pickup windows, pickup location, and the responsible staff member.
3. Run a complete trial shift. Check opening, available inventory, online payment matching the reservation, a failed payment, refund handling, ready notification, valid, unpaid, unready, and repeated pickup QR scans, refrigerated storage, uncollected orders, and the ability to pause an offer immediately.
4. During the 3–4 week pilot, record enough results to compare branches, offer types, and time windows. Collect feedback from partners and customers.

## Pilot Metrics

| Metric | Calculation | Proposed target |
| --- | --- | --- |
| Inventory or price errors after confirmation | Reservations cancelled for these reasons / reservations marked ready | <2% |
| Pickup completion | Collected / ready reservations after their pickup window closes | ≥80% |
| Time to publish an offer | Actual time to publish a new batch of an existing catalog item | Median ≤45 seconds |
| Average order value | Total online payments for collected reservations / collected reservations | Track for both offer types |
| Partner outcome | Value recovered relative to a comparable period, accounting for added staff time | Positive |
| Platform economics | Platform revenue less actual variable costs | Positive in the paid model scenario |

Report counts alongside rates when sample sizes are small. Track stock errors, branch declines, customer cancellations, and missed pickups separately. Estimate food waste prevented against the branch's baseline.

## Sales Readiness

Complete the [draft partner terms](partner-terms.md) with each branch.

Verify the contact channel, shift owner, package and refrigerated storage checks, allergen procedures, online payment, receipt and refund handling, dated pickup windows, complaint handling, and the ability to find affected reservations. For an unsafe product, pause the affected offer and record the reason. Reopen it after the responsible person verifies the correction.

Record the approved build version, selected platform and distribution route under D09. Verify installation and the expected roles on a customer device and a staff device. Record the account deletion request route, responsible person, identity check, retention exceptions and outcomes from a synthetic rehearsal before closed pilot sales.

Verify fiscal and online trading requirements for the launch date. Law O‘RQ-1173 on electronic commerce takes effect on December 12, 2026. [O‘RQ-1173](https://lex.uz/docs/-8468724)

## Readiness Review · December 2, 2026

The founder approved Click and the order rules in D08–D10. Synthetic API and Flutter checks can support a rehearsal. Closed sales require the dated sign-offs and observed outcomes below.

| Gate | Owner | Evidence to record |
| --- | --- | --- |
| Pilot coverage and branch | Founder and partner | Confirm pilot area, participating branch, categories, pickup point, opening hours, and which details may appear publicly. Record a branch alias and approval date in shared evidence. |
| Shift operation | Branch lead and pilot operator | Assign primary and backup roles. Confirm a dated pickup window, the preparation deadline at its start, the complaint route, and escalation coverage through closing. |
| Food safety and allergens | Branch lead | Agree on category cutoffs and storage checks, package and allergen verification, isolation and escalation for unsafe stock, and a named role that approves resale after a stock recheck. The shift operator records the observed rehearsal. |
| Click merchant and refunds | Founder, partner finance, and Click merchant contact | Confirm access to an approved test merchant and callback configuration. Run a provider-confirmed charge and reversal, retain redacted references and timestamps, and agree on who initiates and reconciles refunds and exceptions. [Click Shop API](https://docs.click.uz/shop-api/requests) · [Click Merchant API](https://docs.click.uz/merchant-api/requests) |
| Fiscal receipts and settlement | Founder and partner finance | Name the fiscal seller, decide receipt issuance and correction on reversal, reconcile provider and branch totals, and confirm fees and settlement schedule. [Click fiscalization guide](https://docs.click.uz/merchant-api/fiscalization) · [Uzbek electronic commerce amendments](https://lex.uz/docs/-8468724) |
| Device distribution and sign-in | Founder and technical owner | Proposed first platform is Android because the current project builds an Android APK. Propose Play internal testing when the owner has a Play Console account and an approved signed build. Record the build, install route, and role verification on separate customer and staff devices. [Play internal testing](https://support.google.com/googleplay/android-developer/answer/9845334) |
| Account deletion | Founder and pilot operator, with privacy review | Propose an in-app request entry under Help or Account. Assign an operator, verify the request through the registered account channel, track the case, revoke access, apply the approved deletion and retention schedule, and communicate the outcome and any exception. Rehearse with a synthetic identity before sales. [Uzbek personal data law](https://lex.uz/docs/-4396419) |
| Sales decision | Founder | Record dated review, participant roles, approved build, evidence links, and the go/no-go outcome after the two-device and branch rehearsals. |

### Shift sequence for review

1. Before opening sales, confirm both offer categories, the correct dated window, packaging, storage and allergens. Record available Nasiba units separately from walk-in stock.
2. During the shift, confirm price, quantity and payment status before preparation. The customer may pay during the hold of up to 10 minutes, ending at pickup start. Mark paid orders ready before that start.
3. Before the original pickup start, an eligible paid customer cancellation receives a full refund. A paid order the branch cancels receives a full refund. A ready order missed by the customer expires without a refund.
4. At collection, scan the in-app QR on the assigned staff device, inspect the goods, and record handover within the published window. If a quality concern arises, isolate the stock, suspend the affected offer, and review notices and refunds. Verify that eligible stock is available and fit for resale before returning it.
5. After closing, reconcile reservations, payments, receipts, refunds and allocations. Record incidents with an owner and due date. Keep personal information, private agreements and merchant credentials in their approved systems.

### Sign-off record

Record the actual review date, branch alias, approving roles, outstanding gate and owner, redacted evidence link, and the founder’s decision. Branch and partner confirmation, approved test merchant evidence, distribution, and the deletion rehearsal are pending.

