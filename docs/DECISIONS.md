# Decision Log

| ID | Status | Decision or question | Owner and timing |
| --- | --- | --- | --- |
| D01 | Agreed | The project is named Nasiba. Individual Items and Surprise Bags are both in the MVP. | Founder |
| D02 | Agreed | Flutter/Dart mobile app, .NET 10 backend, and React public landing page. | Founder |
| D03 | Agreed | Codex is the primary assistant for specification, planning, and later implementation and review. Vasl provides the documentation workflow example. The current milestone covers documentation. | Founder |
| D04 | Proposed | OpenSpec 2.2.0, GitHub issues and PRs, squash merge, and CI checks. | Founder and Codex, when the team starts work |
| D05 | Proposed | Pilot in one area across 3–5 branches. Focus on packaged Individual Items and bags from bakeries or pastry shops. | Founder and partner, before the pilot |
| D06 | Agreed | Branch staff use a role-specific area of the Flutter app. The public React landing page serves customers and prospective partners. | Founder and technical owner, December 2, 2026 |
| D07 | Open | Area, branches, opening hours, offer categories, a safe pickup buffer for each category, allergen procedures, and shift owner. | Founder and branch lead, before the pilot |
| D08 | Open | Payment hold duration, preparation and confirmation deadlines, customer cancellation cutoff and reminders, and receipt procedures. | Founder and branch, before approving the reservation workflow |
| D09 | Open in part | The founder confirmed Flutter 3.50.1 with bundled Dart 3.14.0 on December 2, 2026. Sign-in, map and directions provider, notification channel, data retention and deletion, Android and iOS distribution order, and the React version remain open. | Founder and technical owner, before the relevant task |
| D10 | Open | Online payment provider, fiscal and legal responsibilities, settlement, commission or subscription, and refund policy for customer cancellations and missed pickups. | Founder and partner, with relevant decisions due before pilot sales |
| D11 | Open | Final visual direction, logo, domain and social handles, and public contact channel. | Founder and Codex, before public launch |
| D12 | Agreed | The MVP UI uses Uzbek in Latin script. Russian and other languages depend on partner and customer needs. | Founder, December 2, 2026 |
| D13 | Agreed | For both offer types, the customer reserves first and then pays online in the app. Payment is required for pickup. | Founder |
| D14 | Agreed | Each branch sets its daily pickup window with a specific date, start time, and end time. Customers see the window before reserving. | Founder |
| D15 | Agreed | Creating a reservation generates a pickup QR code in the customer app. At pickup, the customer opens the reservation and branch staff scan the QR code to verify the order before handover. | Founder |
| D16 | Agreed | Each task uses a separate `<type>/<task-name>` branch, pushed to `origin` with a descriptive PR to `main`. GitHub deletes the PR head branch after merge. | Founder |

On December 2, 2026, the founder approved building the backend workflows for #7 alongside the acceptance tests for #6. Test settings use a 10-minute hold, cancellation before the recorded pickup start, and a full refund intent for eligible paid cancellation. This approval covers synthetic verification. Live D08, D09, and D10 settings remain open.

OpenSpec scenarios may use example values for proposed or open settings. Record the relevant decision and supporting evidence here before applying those settings to real sales.

## Pilot proposals for D08–D10

- **D08 and D10** — Use the start of the confirmed pickup window as the proposed cutoff for ordinary self-service cancellation. Show the exact cutoff and refund outcome before confirmation. Send an eligible paid refund back through the original payment method and show its status. The founder and partner confirm eligibility, exceptions and the real refund terms before sales.
- **D09** — Provide an account deletion request route reachable from the mobile app. A supported request process is sufficient for the closed pilot. Record how identity is verified, which personal data is deleted, which financial records must be retained, the applicable periods, and who verifies completion before issuing the pilot build. Confirm the distribution platform and access route with the founder.

The proposals use the in-app cancellation and order follow-up patterns documented by both marketplaces. Their published cutoffs differ. [Too Good To Go US terms, §§3.2–3.6](https://www.toogoodtogo.com/en-us/legal/terms-and-conditions-using-the-app) · [Sirly public offer, §9](https://sirly.uz/offer/) · [Too Good To Go privacy policy, §11](https://www.toogoodtogo.com/en-us/legal/privacy) · [Sirly privacy policy, §§7 and 10](https://sirly.uz/privacy/)
