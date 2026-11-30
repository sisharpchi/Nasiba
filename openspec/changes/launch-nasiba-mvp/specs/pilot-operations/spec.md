## ADDED Requirements

### Requirement: Enforce branch and customer permissions
The system SHALL limit staff actions to their assigned branches and grant customers access to full details only for their own reservations.

#### Scenario: Access another branch
- **WHEN** staff from branch X attempt to open branch Y's queue or complete a handover for branch Y
- **THEN** the system denies the action and keeps branch Y reservation details private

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
