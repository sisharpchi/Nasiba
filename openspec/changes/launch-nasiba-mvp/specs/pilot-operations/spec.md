## ADDED Requirements

### Requirement: Enforce branch and customer permissions
The system SHALL limit staff actions to their assigned branches and grant customers access to full details only for their own reservations.

#### Scenario: Access another branch
- **WHEN** staff from branch X attempt to open branch Y's queue or complete a handover for branch Y
- **THEN** the system denies the action and keeps branch Y reservation details private

#### Scenario: Open another customer's reservation
- **WHEN** customer A requests the details, pickup QR or cancellation of a reservation owned by customer B
- **THEN** the system denies access without exposing the reservation details or changing its state

### Requirement: Suspend unsafe offers
Branch staff or an authorized operator SHALL be able to suspend an unsafe, expired, or incorrectly batched offer and notify customers with affected active reservations.

#### Scenario: Damaged packaging
- **WHEN** staff suspend a kefir batch with a ready reservation because the packaging is damaged
- **THEN** the offer closes, the paid reservation is cancelled and sent for refund handling, the reason is recorded, and the customer is notified

#### Scenario: Safe window closes
- **WHEN** the 20:00 test cutoff is reached
- **THEN** the system prevents new reservations and handovers for the affected offer

### Requirement: Record comparable pilot outcomes
The system SHALL provide the pilot operator with records of completed reservations, missed pickups, stock issues, and branch cancellations by offer type and branch.

#### Scenario: Compare pilot outcomes
- **WHEN** one bag is collected and one confirmed kefir reservation is cancelled because of a stock error
- **THEN** the report counts the outcomes separately using the relevant offer type and reason

### Requirement: Verify pilot distribution and the data request process

Before closed pilot sales, the pilot operator SHALL verify installation of the approved mobile build through the selected test distribution channel and run the agreed account deletion request process using synthetic data. The agreed process SHALL identify the request owner, identity verification, retention exceptions and the outcome communicated to the requester.

#### Scenario: Install and exercise the approved pilot build
- **WHEN** pilot users use the agreed distribution instructions on the selected customer and staff devices
- **THEN** they can install the recorded build and sign in with the expected role

#### Scenario: Rehearse a deletion request
- **WHEN** a synthetic customer requests deletion through the support or self-service route shown in the app
- **THEN** the responsible person or system follows the agreed identity verification and data handling procedure
- **AND** the customer receives the outcome, including any applicable retention exception
