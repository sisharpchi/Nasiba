## ADDED Requirements

### Requirement: Use allocated inventory
Reservable inventory SHALL consist of units that branch staff physically set aside and that are free of other reservations or offer allocations.

#### Scenario: Register inventory and allocation
- **WHEN** a branch has 20 kefir units and staff set aside and publish 3 units for Nasiba
- **THEN** the customer sees 3 units available to reserve

#### Scenario: One unit moves to a bag
- **WHEN** staff transfer one of 3 available units into a bag
- **THEN** individual availability falls to 2 and the system allocates the unit to the bag once

#### Scenario: Attempt to move a reserved unit
- **WHEN** staff try to move the last unit into a bag after a customer has reserved it
- **THEN** the system rejects the transfer and preserves the reservation

### Requirement: Handle concurrent inventory operations
Concurrent reservations and transfers against the same allocation SHALL preserve the correct available quantity and prevent negative inventory.

#### Scenario: Two customers try to reserve the last unit
- **WHEN** two customers concurrently try to reserve the last kefir unit
- **THEN** the system creates one reservation and tells the other customer the item is sold out

#### Scenario: Reserve or transfer the last unit
- **WHEN** a reservation and a bag transfer are requested concurrently for the same last unit
- **THEN** one operation succeeds and the system counts the unit once
