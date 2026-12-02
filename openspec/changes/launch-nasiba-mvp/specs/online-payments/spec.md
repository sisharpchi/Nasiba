## ADDED Requirements

### Requirement: Pay online after reserving

For the first MVP the system SHALL accept online payment through Click. It SHALL hold the selected units and total for up to 10 minutes, ending no later than the original pickup start or any earlier applicable sale cutoff. Only verified provider confirmation for the reserved amount SHALL move an active reservation to paid and awaiting preparation.

#### Scenario: Reserve then pay
- **WHEN** a customer reserves an Individual Item or Surprise Bag and the payment provider confirms the reserved total online while the hold is active
- **THEN** the app shows payment confirmation and staff can prepare the reservation

#### Scenario: Failed payment during the hold
- **WHEN** an online payment attempt fails before the hold expires
- **THEN** the reservation remains awaiting payment and the customer can retry before the deadline

#### Scenario: Duplicate payment notification
- **WHEN** the provider repeats a confirmation for the same payment
- **THEN** the system records one payment and advances the reservation to preparation only once

#### Scenario: Payment amount differs
- **WHEN** the provider confirms a payment for an amount that differs from the reserved total
- **THEN** the system leaves the reservation unconfirmed and flags the payment for reconciliation

### Requirement: Refund late charges and unfulfilled paid reservations

The system SHALL track refund status separately from the reservation. A verified charge for an expired hold, a distinct duplicate charge, or a paid reservation cancelled because the branch cannot fulfill it SHALL enter refund handling.

#### Scenario: Payment arrives after the hold expires
- **WHEN** the provider confirms a charge after the unpaid hold has expired
- **THEN** the system keeps the reservation expired and initiates a refund for the verified charge

#### Scenario: Provider confirms a distinct second charge
- **WHEN** the provider confirms a second distinct successful charge for a reservation already paid in full
- **THEN** the system preserves the original payment and order state and sends the additional charge for refund handling

#### Scenario: Branch cannot honor paid pickup
- **WHEN** the branch cancels a paid reservation because it cannot prepare the goods or honor the confirmed pickup window
- **THEN** the customer is notified and the system initiates a refund for that reservation
