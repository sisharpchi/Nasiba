## ADDED Requirements

### Requirement: Find nearby offers
The app SHALL show active Individual Item and Surprise Bag offers by branch in a list and on a map.

#### Scenario: Both offer types at one branch
- **WHEN** the Chilonzor branch has 3 kefir units and 4 Surprise Bags available to reserve
- **THEN** the map shows the branch and the list shows both offers with their respective quantities

#### Scenario: Location access denied
- **WHEN** the customer denies location access and manually selects Chilonzor
- **THEN** the app shows offers in that area

### Requirement: Show offer details
The app SHALL show the branch address and directions, information relevant to the offer type, current availability, price, and the exact pickup date, start time, and end time in branch local time.

#### Scenario: Packaged kefir
- **WHEN** the customer opens an offer for 500 ml of kefir priced at 8,000 UZS
- **THEN** the branch address, directions action, expiry date, current quantity, and the dated pickup window with start and end times are visible

#### Scenario: Surprise Bag
- **WHEN** the customer opens the Bakery Bag offer
- **THEN** the app displays the category, price, bag count, the dated pickup window with start and end times, available allergen information, and a notice that contents vary with daily availability
