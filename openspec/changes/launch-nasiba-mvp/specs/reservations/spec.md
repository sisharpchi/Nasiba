## ADDED Requirements

### Requirement: Reserve all selected offers at one branch
The system SHALL reserve all selected offers from the same branch and dated pickup window together or leave inventory unchanged.

#### Scenario: Kefir and a bag
- **WHEN** a customer selects 1 kefir and 1 bag from the same branch and both are available
- **THEN** the system creates one reservation awaiting payment and reduces both available quantities

#### Scenario: One offer is sold out
- **WHEN** kefir is available but the bag is sold out when the request arrives
- **THEN** the system rejects the whole request and the kefir quantity stays the same

#### Scenario: Offers from different branches
- **WHEN** the two selected offers belong to different branches
- **THEN** the system refuses to create a single reservation

#### Scenario: Offers have different pickup windows
- **WHEN** two selected offers from the same branch have different dates or pickup windows
- **THEN** the system declines the combined reservation without reducing either offer’s available quantity

#### Scenario: Retry after a connection drop
- **WHEN** the same reservation request is sent again with the same identifier
- **THEN** the system returns the original result without creating another allocation

### Requirement: Show status and close expired reservations
The system SHALL display the exact pickup window and reservation status, allow preparation only after verified payment, and close the reservation when the applicable deadline passes.

#### Scenario: Staff confirm the reservation
- **WHEN** branch staff confirm that the full allocation for a paid reservation is available and fit for sale
- **THEN** the customer sees the ready status alongside the existing QR code, branch, and pickup date, start time, and end time

#### Scenario: Payment hold expires
- **WHEN** the 10-minute test payment hold expires without verified payment
- **THEN** the reservation expires, the customer sees the updated status, and staff can recheck held units before making them available again

#### Scenario: Inventory after cancellation
- **WHEN** the customer cancels within the agreed window
- **THEN** the system closes the reservation and units become reservable again once branch staff recheck and confirm them
