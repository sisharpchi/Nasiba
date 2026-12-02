## ADDED Requirements

### Requirement: Serve shared marketplace state

The .NET backend SHALL expose documented HTTP operations for public offers and authenticated customer and staff workflows. It SHALL apply ownership and branch authorization on the server and store branch, inventory, reservation, payment, refund and handover records in a transactional database with versioned migrations.

#### Scenario: Publish then restart the API
- **WHEN** assigned staff publish an offer and the API restarts against the same database
- **THEN** the offer retains its branch, dated window and available quantity

#### Scenario: Two API instances compete for the last unit
- **WHEN** two clients compete for the same last available unit through separate API instances on the same database
- **THEN** one operation claims the unit and the recorded availability is consistent with that outcome

#### Scenario: Retry after the service restarts
- **WHEN** the service restarts after committing a reservation, verified payment or handover and receives the original request or event again
- **THEN** it preserves the original outcome with one allocation, payment or handover as applicable
- **AND** any existing refund record retains its status
