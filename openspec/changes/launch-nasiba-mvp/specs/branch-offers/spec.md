## ADDED Requirements

### Requirement: Manage batches by branch
The system SHALL manage the same product with different expiry dates as separate branch offers.

#### Scenario: Register an unrecognized barcode
- **WHEN** assigned staff enter an unknown product barcode in their branch's staff area
- **THEN** staff can register its product information in the branch catalog
- **AND** staff verify the expiry date printed on the package before publishing its batch

#### Scenario: Same barcode with two expiry dates
- **WHEN** a branch allocates kefir with the same EAN and expiry dates of December 2 and December 5
- **THEN** each offer has its own expiry date, price, and allocated quantity

#### Scenario: Expiry date missing
- **WHEN** staff have yet to verify the date for packaged kefir
- **THEN** the system prevents staff from publishing the offer

### Requirement: Publish Surprise Bags
The system SHALL manage prepared or allocated bags by branch, including category, price, quantity, applicable safe pickup window, and allergen information.

#### Scenario: Prepared bakery bags
- **WHEN** staff publish 4 prepared bags with a price and a safe pickup window
- **THEN** exactly 4 bags become available to reserve at the branch

#### Scenario: Pickup window exceeds the applicable cutoff
- **WHEN** the earliest applicable cutoff for the contents is 20:00 and staff request pickup through 21:00
- **THEN** the system rejects the requested window
