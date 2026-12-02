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
The system SHALL display the exact pickup window and reservation status, allow preparation only after verified payment, and close the reservation when the applicable deadline passes. Staff SHALL confirm preparation before the original pickup start. The app SHALL show ready and branch cancellation notifications.

#### Scenario: Staff confirm the reservation
- **WHEN** branch staff confirm that the full allocation for a paid reservation is available and fit for sale
- **THEN** the customer sees the ready status alongside the existing QR code, branch, and pickup date, start time, and end time

#### Scenario: Payment hold expires
- **WHEN** the 10-minute test payment hold expires without verified payment
- **THEN** the reservation expires, the customer sees the updated status, and staff can recheck held units before making them available again

#### Scenario: Preparation deadline and ready no-show
- **WHEN** a paid reservation is unprepared when its original pickup window starts
- **THEN** it is cancelled as a branch failure, a full refund is initiated and the customer is notified in the app
- **AND** a ready reservation remains available through its pickup window and expires without a refund when the customer does not collect it

#### Scenario: Inventory after cancellation
- **WHEN** the customer cancels within the agreed window
- **THEN** the system closes the reservation and units become reservable again once branch staff recheck and confirm them

### Requirement: Let a customer cancel an eligible reservation

The app SHALL show the cancellation eligibility and the payment outcome under the D08 and D10 rules before the owner confirms. The owner SHALL be eligible to cancel an active reservation before the original pickup start and receive a full refund for a paid reservation. The backend SHALL recheck eligibility at confirmation and record cancellation and any applicable refund once. The app SHALL show the resulting reservation state and any refund status.

#### Scenario: Cancel an eligible paid reservation
- **WHEN** the owner confirms an eligible cancellation under a policy that refunds the paid amount
- **THEN** the app shows the cancellation and refund status
- **AND** repeating the request creates one cancellation and one refund in total

#### Scenario: Cancellation passes the cutoff before confirmation
- **WHEN** the owner opens the cancellation action before the configured cutoff and confirms after it
- **THEN** the app shows that ordinary cancellation is unavailable while the reservation and payment remain as recorded
