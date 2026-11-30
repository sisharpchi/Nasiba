## ADDED Requirements

### Requirement: Reserve all selected offers at one branch
The system SHALL reserve all selected offers from the same branch together or leave inventory unchanged.

#### Scenario: Kefir and a bag
- **WHEN** a customer selects 1 kefir and 1 bag from the same branch and both are available
- **THEN** the system creates one reservation awaiting confirmation and reduces both available quantities

#### Scenario: One offer is sold out
- **WHEN** kefir is available but the bag is sold out when the request arrives
- **THEN** the system rejects the whole request and the kefir quantity stays the same

#### Scenario: Offers from different branches
- **WHEN** the two selected offers belong to different branches
- **THEN** the system refuses to create a single reservation

#### Scenario: Retry after a connection drop
- **WHEN** the same reservation request is sent again with the same identifier
- **THEN** the system returns the original result without creating another allocation

### Requirement: Show status and close expired reservations
The system SHALL display reservation status, reveal the code once staff mark the reservation ready, and close the reservation when the confirmation or pickup window expires.

#### Scenario: Staff confirm the reservation
- **WHEN** branch staff confirm that the full allocation is available and fit for sale
- **THEN** the customer sees the ready status, code, branch, and pickup cutoff

#### Scenario: Confirmation times out
- **WHEN** staff have yet to respond after the 10-minute test window
- **THEN** the reservation expires and the customer receives the updated status

#### Scenario: Inventory after cancellation
- **WHEN** the customer cancels within the agreed window
- **THEN** the system closes the reservation and units become reservable again once branch staff recheck and confirm them
