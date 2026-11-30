# Nasiba Design Profile

Initial direction. The proposed UI language is Uzbek in Latin script. The brand should feel warm, local, and clear. Nasiba helps people reserve discounted food nearby and pick it up. The proposed visual direction uses a warm neutral background, dark green for primary actions, and real product photography. Review type, colors, and the logo in the mockups.

## Flutter Mobile Screens

| Screen | Primary purpose | Required states |
| --- | --- | --- |
| Nearby offers | List and map, Individual Item and Surprise Bag filters, area, and distance | Loading, empty results, location denied, and offline |
| Offer details | Price, reservable quantity, branch, expiry, dated pickup window with start and end times, and applicable allergen information | Quantity changed, offer closed, and map unavailable |
| Reservations | Quantity, total, online payment, branch, dated pickup window, cancellation, an in-app pickup QR code from reservation creation, and directions | Awaiting payment, payment failed or pending, paid and awaiting preparation, ready, cancelled, expired, and collected |
| Partner area | Set daily pickup windows, publish an offer, view the queue, prepare reservations, scan in-app customer pickup QR codes, and report issues | Product missing from catalog, sold out, unpaid or unready reservation, wrong branch, out-of-window scan, or already collected |

Prioritize name, price, distance, availability, and the relevant time on offer cards. Use text alongside color to communicate status. Provide a list, address, and directions alongside the map. Use the reservation status to tell customers to wait for confirmation before heading to the branch. Show the address again on the reservation confirmation whenever the customer switches branches. On the pickup screen, show the QR code at a scannable size with the reservation status and pickup window. Explain why a QR code shown before payment or preparation is pending.

## Public React Landing Page

- Draft headline: **Reserve discounted food from a nearby store.**
- Use two realistic offer examples to explain how Individual Items and Surprise Bags work.
- Explain the three steps: find an offer, reserve and pay online, then show the in-app QR code for staff to scan during the displayed pickup window.
- Show confirmed pilot coverage and contact details. If the app is pending release, state the pilot status.
- Partner call to action: **Become a partner.** Link it to the live contact channel.
- Check readability on mobile, keyboard access, visible focus, text contrast, and descriptive links. Use genuine partner logos, correct branch information, and substantiated discount figures.

Review both offer cards, reservation states, and the mobile and desktop landing page mockups before implementation. The English copy above describes the intended content for localization.
