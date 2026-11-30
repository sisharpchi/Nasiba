## ADDED Requirements

### Requirement: Publish a daily pickup window

Authorized branch staff SHALL publish the pickup date, start time, and end time in branch local time. Both offer types SHALL show that window before reservation. The start MUST be earlier than the end on the published date. The window MUST fit branch hours and applicable offer safety cutoffs.

#### Scenario: Branch publishes its evening window
- **WHEN** staff set December 2 from 18:00 to 20:00 as their branch pickup window and publish both offer types for that date
- **THEN** customers see December 2, 18:00–20:00 on both offers before reserving

#### Scenario: Invalid window
- **WHEN** staff enter a window that extends beyond branch opening hours or the offer's safety cutoff
- **THEN** the system rejects publishing that offer for the window

#### Scenario: Branch changes its schedule after payment
- **WHEN** staff change the December 2 window to 19:00–20:00 after a customer has paid for the 18:00–20:00 window
- **THEN** the changed window applies to new reservations and the paid reservation retains 18:00–20:00
- **AND** if the branch cannot honor the original window, it uses the cancellation and refund flow and notifies the customer

### Requirement: Issue an in-app pickup QR code at reservation creation

The system SHALL issue one pickup QR code when it creates a reservation. The customer SHALL be able to reopen it in the app before and after payment. The QR code SHALL identify the reservation without exposing personal or payment data in its payload.

#### Scenario: Open the QR before paying
- **WHEN** a customer successfully reserves an Individual Item or Surprise Bag and opens the reservation before paying
- **THEN** the app displays its QR code and the awaiting payment status

#### Scenario: Reopen the QR after payment and preparation
- **WHEN** the same customer pays, the branch marks the order ready, and the customer reopens it in the app
- **THEN** the app displays the same QR code with the ready status and confirmed pickup window

### Requirement: Scan the customer QR and hand over a paid reservation once

Authorized staff at the designated branch SHALL scan the QR code shown in the customer’s app. The system SHALL verify payment, readiness, branch, window, and prior collection. Staff MAY complete handover once after a successful scan and a goods check. The system MUST recheck eligibility when recording collection. The pickup window includes its start and excludes its end.

#### Scenario: Staff scan the QR within the confirmed window
- **WHEN** the customer shows the QR from their reservation screen at 18:30 for a paid, ready order with a window of 18:00–20:00 on that date
- **AND** authorized staff at the correct branch scan it and complete handover
- **THEN** the system records the reservation as collected without another payment

#### Scenario: QR is scanned after collection
- **WHEN** staff scan the QR for a collected reservation again
- **THEN** the system shows the reservation was already collected and creates no additional handover or payment record

#### Scenario: Wrong branch or time
- **WHEN** staff scan the QR at another branch, on another date, before 18:00, or at or after 20:00 for the example window
- **THEN** the system rejects the handover

#### Scenario: Reservation is unpaid or not ready
- **WHEN** staff scan a QR for an unpaid reservation or a paid reservation that is still being prepared
- **THEN** the system shows the applicable status and rejects the handover

#### Scenario: Two staff devices attempt the same pickup
- **WHEN** two authorized staff devices try to redeem the same ready reservation concurrently
- **THEN** only one handover can be recorded

#### Scenario: Connection drops after physical handover
- **WHEN** a paid reservation was handed over within the confirmed window but the app did not save the handover immediately
- **THEN** the shift lead can reconcile the existing reservation once using the actual handover time
