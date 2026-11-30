# Nasiba MVP Workflows

## Role Responsibilities

| Action | Owner | Observable outcome |
| --- | --- | --- |
| Prepare a branch | Pilot operator and branch lead | Correct address, map pin, staff assignment, hours, and pickup location |
| Publish a batch or bag | Branch staff | Price, allocated quantity, and safe window for the selected branch |
| Reserve offers | Customer | Selected quantity from one branch, recorded price, and awaiting confirmation status |
| Check the allocation | Branch staff | Ready notification and pickup code once every item is prepared |
| Hand over the order | Branch staff | Completed register sale at the agreed price and one handover record |
| Handle an incident or missed pickup | Branch staff and pilot operator | Recorded reason, affected reservation, appropriate notification, and inventory recheck |

## One Branch, Two Offer Types

1. The branch lists 3 allocated kefir units and 4 prepared bakery bags. Both types appear at the same map pin.
2. Moving one kefir unit into a bag reduces individual availability to 2. Bag availability reflects the count of prepared bags. Both sides of an allocation transfer succeed together. Staff can move only unreserved units.
3. A customer can select 1 kefir and 1 bag from the same branch. Both lines are reserved together. A reservation and a bag transfer competing for the last unit can produce only one successful outcome.
4. When staff mark the reservation ready, the app displays the code and retains the price. Staff check the product, package, expiry, and price. Handover is completed after the register sale succeeds. If the connection drops after payment, staff use the existing receipt and avoid charging again. The shift lead checks the receipt and actual handover time. Reconciliation may record a single handover that actually occurred within the permitted window. If the goods have yet to be handed over, current time and safety checks apply.

## Exceptions

- If stock is insufficient or confirmation is late, close the entire reservation, record the reason, and notify the customer of the status.
- When a customer cancels or misses pickup, keep the allocation off sale until branch staff check it and reopen it.
- If a safety cutoff, damaged package, or incorrect batch blocks an offer, existing ready reservations cannot be handed over. If one line is affected, the pilot cancels the full reservation and the customer can select offers again.
- Apply the earliest relevant cutoff of the bag contents. Display allergen information according to the branch's verification procedures. Show a discount percentage when the reference price is verified.
- If the customer denies location access, offer manual area selection. If a download link is unavailable, show the pilot status on the landing page.
- Open settings are tracked in [D05–D12](../../../docs/DECISIONS.md). The 10-minute limit, 20:00 cutoff, 3-unit quantities, prices, and dates in the specifications are test fixtures. Set pilot values separately.

## Readiness

Test customer and staff workflows for both offer types on a device. Each task records its specification coverage and evidence in [tasks.md](tasks.md). Sales begin once the [pilot readiness criteria](../../../docs/PILOT.md) are met.
