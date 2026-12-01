# What Nasiba can learn from Too Good To Go and Sirly

Reviewed on 1 December 2026. This product and design reference is for the people designing the Flutter customer and staff journeys, the React landing page and the first partner shift. The [product specification](../SPEC.md), [decision log](../DECISIONS.md) and [OpenSpec change](../../openspec/changes/launch-nasiba-mvp/design.md) govern implementation. Screen layouts and experiments proposed here are inputs to review.

## Product idea and public evidence

Too Good To Go makes uncertain surplus easy to sell as a recognizable unit. A bakery can offer a bag and a collection window before it knows the exact pastry mix. The customer can browse a map, filter by preference and save favorite offers. The US home page connects nearby value with reducing waste, then gives businesses a separate path to sell surplus. [US home](https://www.toogoodtogo.com/en-us) · [App walkthrough](https://www.toogoodtogo.com/en-us/how-does-the-app-work) · [Partner walkthrough](https://www.toogoodtogo.com/en-us/become-a-partner)

Sirly explains the purchase through a familiar local occasion, discounted food from a café at certain hours. Its Uzbek landing page leads into an explanation of a surprise set, three steps, download links, a partner invitation, frequently asked questions and support. The public offer explains what happens when a customer pays, arrives late, or finds a problem with the order. This gives a customer somewhere to check the promise after seeing the promotion. [Sirly home](https://sirly.uz/) · [FAQ](https://sirly.uz/#faq) · [Public offer, sections 5–9](https://sirly.uz/offer/)

**Nasiba's opportunity** is to answer two different shopping questions on one local map. A customer buying kefir wants the exact size, expiry and remaining units. Someone reserving a bakery bag accepts a changing assortment and needs to know the category, available allergen information, price and pickup time. Both need confidence that the right branch has set the food aside. Use these two examples in the first prototype and in the first partner rehearsal. [Offer definitions and rules NAS-01–09](../SPEC.md)

## Which patterns transfer

| Customer or partner need | Too Good To Go, US | Sirly, Uzbekistan | Nasiba design choice |
| --- | --- | --- | --- |
| Find something worth the trip | Nearby map, discovery feed, filters, pickup today or tomorrow, favorites | Leads with familiar venues and a discounted surprise set | Lead with available offers in the selected area. Keep list and map in sync. Show branch, price, remaining quantity and dated pickup time together. |
| Understand the purchase | A bag has a price and variable contents | Explains the set before showing the three ordering steps | Show the two offer types side by side on the landing page. Mark exact packaged goods and variable bag contents in the list and detail views. |
| Understand the price | Public examples frame savings relative to retail value | Promotes a threefold price comparison | Lead with the payable UZS total. Show a comparison for a bag only when the branch can support the reference price. |
| Know when food is reserved | Public journey combines reservation and payment. US terms describe authorization and charging according to the payment method. | The public offer ties allocation to confirmed payment and an order identifier (§6.2). | Hold all selected units at reservation creation and display the deadline. A timely verified payment for the reserved amount releases the order to preparation. |
| Identify a pickup | Customer swipes the in-app receipt in front of staff. A separate friend-pickup feature exists. | Customer presents an order identifier or QR. The scan is one form of evidence in a dispute (§8). | Display the same QR from creation onward. Assigned staff scan, check the goods and record a single eligible handover. |
| Recover from a failed visit | US terms distinguish customer and store cancellations, including less surplus than forecast. | The offer distinguishes cancellation before the window, a missed pickup and partner failure (§9). | Show who cancelled, what happened to the payment, and how to get help. Record branch failure separately from customer no-show in the pilot. |
| Give a partner a reason to join | Business page explains setting up bags, choosing a collection time and reaching nearby customers. | Dedicated partner path and a six-month fee promotion | Demonstrate how to publish one batch and one bag and what a shift earns after staff time. Commercial terms require a partner agreement. |
| Encourage another purchase | Favorites help customers revisit a known offer. | The public offer describes the Qovun bonus programme (§11). | First measure repeat collections and whether the same area has supply on different days. Test favorites if returning customers repeatedly search for the same offer. |

Source detail for the comparisons above. [Too Good To Go discovery](https://www.toogoodtogo.com/en-us/how-does-the-app-work) · [US collection guide](https://www.toogoodtogo.com/en-us/how-to-collect-too-good-to-go) · [US consumer terms, sections 3–5](https://www.toogoodtogo.com/en-us/legal/terms-and-conditions-using-the-app) · [Sirly public offer](https://sirly.uz/offer/) · [Sirly partner promotion](https://sirly.uz/#percent)

## Visual design and original page layouts

Both landing pages use large headings to separate the value proposition, the steps and the business invitation. In the rendered US page, the main heading measured 72 CSS pixels at a 1440-pixel viewport and 40 at 390. Product and storefront imagery sit alongside an editorial sequence with cream, teal and coral text. On Sirly, the corresponding heading measured 60 and 36 pixels. White display text, dark green section headings, bright accents and short verb-led step cards make the Uzbek page easy to scan. At both tested widths each page's document width matched the viewport. These are browser observations of the public pages. [Too Good To Go](https://www.toogoodtogo.com/en-us) · [Sirly](https://sirly.uz/)

| Surface | Suggested reading and action order |
| --- | --- |
| React, narrow screen | One sentence explaining pickup → available download action or truthful pilot status → two sample offers → three pickup steps → confirmed coverage and support → partner contact. Keep branch, price and time as selectable text. |
| React, wide screen | Put the value proposition and primary action next to an original local product photograph. Place the two example offers alongside each other below it. Give the partner invitation a distinct destination that explains the next step. |
| Flutter, nearby | Area picker → list/map switch → type and category filters → offer cards. Each card starts with the product or bag category and price. Follow with branch, distance when known, dated pickup time and quantity. Keep the selected area and filters when switching views. |
| Flutter, detail | For a known item, place variant, package size and expiry beside price. For a bag, place variable contents and available allergen information there. Put the address, pickup date, start and end time above the quantity control and reserve action. Refresh changed availability before asking the customer to try again. |
| Flutter, reservation | Show current status and next action above the QR, followed by branch, address, confirmed window, quantities, total and support. In the unpaid state the action is payment. Once paid, explain preparation. When ready, prioritize directions and the QR. |
| Flutter, branch staff, proposed | Show assigned branch, shift date and window first. Group paid orders requiring preparation and ready orders awaiting handover. Keep publishing stock and scanning a customer QR easy to reach. On scan, show the order lines and the result before physical handover. |

For Nasiba, start with the warm neutral background, dark green action color and real product photography in the [design profile](../design-profile.md). Photograph an actual item or use a clearly marked synthetic example. Label an illustrative bag photo so the image cannot promise its exact contents. Use the proposed Uzbek Latin interface to test labels such as **Alohida mahsulot**, **Tarkibi o‘zgaruvchan to‘plam**, **To‘lov kutilmoqda** and **Olib ketishga tayyor** with customers and staff. Keep the UI readable at enlarged text sizes. Pair every state color with words, give the map a list equivalent, announce status changes to assistive technology, and verify keyboard focus on the landing page. Design the pickup screen around a high-contrast QR with clear space on all sides.

## One order across customer, branch and operator

The example below uses a fictional branch, stock and window. It illustrates the Nasiba rules that a visual replica alone would miss. [Inventory](../../openspec/changes/launch-nasiba-mvp/specs/offer-inventory/spec.md) · [Reservations](../../openspec/changes/launch-nasiba-mvp/specs/reservations/spec.md) · [Payments](../../openspec/changes/launch-nasiba-mvp/specs/online-payments/spec.md) · [Pickup](../../openspec/changes/launch-nasiba-mvp/specs/pickup/spec.md)

1. **Open the shift.** Branch A publishes 2 December, 18:00–20:00 local time. Staff check the package expiry for each kefir batch and allocate three units plus two separately prepared bakery bags. Stock available for walk-in sale stays separate. Moving food into a bag consumes only available units and the earliest applicable cutoff governs the bag.
2. **Choose and reserve.** A customer chooses one kefir and one bag from that branch and window. One successful request holds both at their quoted total and creates the reservation QR. If another customer takes the last bag first, the entire request fails and the kefir remains available. Retrying the original successful request returns the same reservation.
3. **Pay and prepare.** The customer reopens the order to pay before the hold expires. Staff see the order for preparation after verified payment. An interrupted payment leaves a recoverable status. A repeated provider confirmation advances the order once. A distinct second charge or a verified charge arriving after expiry enters refund handling.
4. **Collect.** The customer sees the ready status and travels to the confirmed address. Assigned staff scan the in-app QR and check both goods. At the point of recording collection, the server rechecks branch, payment, readiness, timing and prior redemption. The example window admits a handover at 18:00 and closes at 20:00. If two devices submit, only one handover is recorded.
5. **Resolve exceptions.** If a damaged kefir batch is found while the mixed order is active, staff pause the offer. The affected active reservation is cancelled as a whole, the customer is notified, and the paid order enters refund handling. In a missed pickup, staff check the remaining food for availability and fitness before reopening inventory. A connection loss after a valid physical handover goes to shift-lead reconciliation with the actual handover time.

| Customer sees | Operational meaning | Next action to communicate |
| --- | --- | --- |
| Awaiting payment / attempt failed | The reservation holds stock until its deadline. | Show total, remaining time and retry while the hold is valid. |
| Payment pending | A final provider confirmation is outstanding. | Offer a status check on the existing reservation. |
| Paid, awaiting preparation | The confirmed amount matches the active reservation. | Tell the customer to wait for the ready status. |
| Ready | The branch has verified the allocation. | Show directions, QR and the original dated window. |
| Cancelled or expired | Pickup is closed. The cause determines the financial outcome. | Show the reason and the applicable refund status or support route. |
| Collected | Staff recorded the handover. | Show completion. Route discrepancies to support with the reservation reference. |

Keep the reservation state, payment state and refund state separate. For example, a branch that cannot fulfil a paid order can cancel it immediately while the refund is still processing. Store the original pickup window on the reservation so a subsequent schedule edit cannot move a paid customer's visit. [Business rules NAS-13–15](../SPEC.md)

## Partner economics, launch and feedback

| Pilot question | What to record | How it guides the next decision |
| --- | --- | --- |
| Is there enough local supply? | Available offers by branch, day, window and type. Record empty searches in the pilot area and whether stock reappears on later days. | Address missing shifts or categories before promoting the area more widely. |
| Does the branch recover value? | Baseline discounts, returns and write-offs, actual collected sales, additional packing and staff time. Time publication of a familiar item. | Compare equivalent shifts and show the branch its net gain and workload. |
| Do customers trust the pickup? | Collected and ready counts after the window, customer no-shows, branch cancellations, inventory errors and complaints separately. | A high no-show count prompts a timing or reminder experiment. Branch cancellations point to allocation and preparation. |
| Can Nasiba sustain the service? | Model actual fee income less payment, refund, support and other variable costs. Track order value and collections separately for each offer type. | Price the service from partner outcomes and the paid-model scenario. Sirly's introductory promotion is a dated competitor offer. |
| Can an impact claim be backed up? | Compare collected units or measured weight with comparable branch write-offs. Note the baseline and assumptions. | Publish only supported pilot figures. Sirly illustrates impact using an assumed one-kilogram set. |

Use the existing pilot sequence of a baseline week, a rehearsal and a proposed three-to-four-week pilot. Report numerators and denominators alongside percentages. The pilot plan proposes at least 80% pickup completion, fewer than 2% confirmed reservations cancelled for stock or price errors, and median publication of a known catalog batch within 45 seconds. These are targets awaiting field evidence. [Nasiba pilot plan](../PILOT.md) · [Sirly impact explanation and partner invitation](https://sirly.uz/)

## Prototype, implementation and verification order

| Order | Deliverable and evidence to collect |
| --- | --- |
| 1. Prototype the purchase promise | Produce original narrow and wide landing layouts, two offer cards, an offer detail and the unpaid, paid and ready reservation views. Ask a customer to identify what is guaranteed, what they will pay, where to go and when to leave. Ask a member of staff to distinguish a displayed QR from a redeemable one. |
| 2. Exercise inventory and money in .NET 10 | Use synthetic branch data for the last-unit race, mixed-order atomicity, hold expiry, wrong payment amount, repeated confirmation and distinct duplicate charge. Check stock, reservation, payment and refund records after each retry. |
| 3. Exercise Flutter discovery and handover | Test manual area selection when location is denied, empty and offline views, same-branch mixed orders, returning from payment and reopening the same QR. Use two devices for wrong-branch, duplicate and boundary-time scans. Run a real handover rehearsal with branch staff. |
| 4. Verify React and distribution | Review both example offers at narrow and wide widths, keyboard navigation and partner contact. Only show coverage and app-store destinations that have been verified. Before accepting pilot sales, rehearse payment, refund, customer notification and branch suspension with the named shift owner. |
| 5. Compare pilot outcomes before expansion | Review each offer type separately and investigate failed pickups. Favorites, friend pickup, loyalty credit, delivery and expansion into non-food categories are distinct future hypotheses. Each needs its own evidence and scope decision. |

For the React and Flutter reviews, use the [public landing scenarios](../../openspec/changes/launch-nasiba-mvp/specs/public-landing/spec.md) and [discovery scenarios](../../openspec/changes/launch-nasiba-mvp/specs/nearby-discovery/spec.md). For shift rehearsal, use the [branch publishing scenarios](../../openspec/changes/launch-nasiba-mvp/specs/branch-offers/spec.md) and [pilot operations scenarios](../../openspec/changes/launch-nasiba-mvp/specs/pilot-operations/spec.md). Issue dependencies and founder decisions still govern scheduling.

## Research coverage

The eleven Replica skills informed different parts of this review. Recon and Diff supplied the public-surface inventory and comparison. Design and Brand informed the visual observations, original page structure and language examples. Architect, Backend and Build translated the journeys into Nasiba state, inventory and interface responsibilities. Test informed the rehearsal cases. Entrepreneur, Launch and Deploy informed the economics, pilot sequence and release checks.

Evidence covers public landing pages rendered at 390 × 844 and 1440 × 900, published customer and partner guides, and consumer terms. Competitor app and staff actions described above come from those public materials. Their private dashboards, internal architecture, live payment settlement and physical handovers were outside the observation. Nasiba layouts, commercial experiments and device checks described here await prototype or pilot verification.
