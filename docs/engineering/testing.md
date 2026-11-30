# Testing and Acceptance

Link every OpenSpec scenario to an automated test or a recorded manual check. Automate inventory, reservation, pickup code, and cutoff rules. Use cases such as 3 kefir units, 4 bags, and a fixed timestamp in test data. Use controlled time for scenarios involving opening hours.

| Area | Required evidence |
| --- | --- |
| Backend | Concurrent attempts to reserve the last unit, all-or-nothing reservation of multiple lines, request retry, allocation shared between offer types, branch permissions, cutoff, and repeated handover |
| Flutter | Both card types and filters, location denied, price and stock changes, pickup code visibility once ready, connection loss, small screens, and long text |
| Partner shift | Staff publish both offer types, hand over a reservation using its code, pause an unsafe batch, and cannot see another branch's reservations |
| React | Mobile and desktop widths, both offer types, keyboard access and focus, live call to action, and no download link until one is available |
| Pilot | Packages, storage, register price and receipt, ready notification, delays, missed pickups, and the quality incident procedure during a trial shift |

Record the commands, results, and limitations in the PR. Run concurrent reservation tests in an environment that exercises shared inventory state. In a two-device test, follow one reservation in the customer app and the branch queue at the same time.
