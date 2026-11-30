## ADDED Requirements

### Requirement: Hand over once at the correct branch
Only the designated branch SHALL hand over a ready reservation once, after verifying the code, goods, pickup window, and matching register price.

#### Scenario: Valid code and receipt
- **WHEN** the correct branch accepts the ready reservation code and completes a register sale at the agreed price
- **THEN** the system records the reservation as collected

#### Scenario: Code is replayed
- **WHEN** the code for a collected reservation is submitted again
- **THEN** the system creates no additional handover or sales record

#### Scenario: Wrong branch or closed pickup window
- **WHEN** staff enter the code at another branch or after the confirmed pickup window
- **THEN** the system rejects the handover

#### Scenario: Connection drops after a register sale
- **WHEN** payment and physical handover occurred within the permitted window, but the app did not save the handover immediately
- **THEN** staff can reconcile the reservation using the existing receipt without another register sale
