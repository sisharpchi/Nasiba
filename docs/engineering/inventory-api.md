# Inventory HTTP API

The .NET 10 API serves the same branch, pickup window, offer, and allocation data to both mobile workflows. It uses PostgreSQL 18 in CI. Each API instance uses the same database connection settings.

## Run the API

Set `ConnectionStrings__Nasiba` to a PostgreSQL connection string supplied by the environment. Set `Authentication__Authority` to the HTTPS OpenID Connect issuer and `Authentication__Audience` to this API's access-token audience. The API applies pending migrations before it starts listening.

Run `dotnet run --project backend/Nasiba.Api` from the repository root. Bootstrap a branch with an operator token, then use an assigned staff token to set its hours, publish a dated window, and publish offers.

The API validates the token signature, issuer, audience, lifetime, and UUID `sub`. It uses the `role` claim for `staff` and `operator` access. An assigned staff operation also checks the current branch assignment stored in PostgreSQL. A customer can use the public endpoint with or without a token. Selecting the pilot sign-in provider remains part of D09.

## HTTP operations

All paths are relative to `/api/v1`. JSON fields use camel case and identifiers are UUIDs. Dates use `YYYY-MM-DD`, and local times use `HH:mm:ss`. A safety cutoff is a branch-local date and time without a UTC suffix or offset, such as `2030-12-02T20:00:00`. Prices are decimal values in UZS.

| Method and path | Access | Request and success response |
| --- | --- | --- |
| `GET /offers` | Public | `200` with an array of branch listings. Each has `branch`, `items`, and `bags`. Branches appear while they have at least one eligible offer with available stock. |
| `PUT /operations/branches/{branchId}` | Operator | `name`, `address`, `timeZoneId`, `staff` (UUID array), and optional `latitude` and `longitude` together. Returns `201` when created, or `409` if the ID already exists. |
| `PUT /operations/branches/{branchId}/staff` | Operator | `staff` replaces the assignment list. Returns `204`. |
| `GET /staff/branches/{branchId}/inventory` | Assigned staff | `200` with `branch`, `openingHours`, `windows`, `batches`, `bags`, `transfers`, and `changes`. This includes paused offers and zero quantities. |
| `GET /staff/branches/{branchId}/catalog/{barcode}` | Assigned staff | `200` with `barcode`, `name`, `category`, `size`, and optional `allergenInformation`. Returns `404` for a product absent from the branch catalog. |
| `PUT /staff/branches/{branchId}/catalog/{barcode}` | Assigned staff | `name`, `category`, `size`, and optional `allergenInformation`. Returns `201` when created, `200` for an identical retry, or `409` when the existing entry differs. |
| `PUT /staff/branches/{branchId}/opening-hours` | Assigned staff | `date`, `opens`, `closes`. Returns `204`. |
| `PUT /staff/branches/{branchId}/pickup-windows` | Assigned staff | `date`, `start`, `end`, within that date's branch hours. Returns `204`. |
| `POST /staff/branches/{branchId}/batches` | Assigned staff | `batch`, `details`, `total`, `allocated`, `unitPrice`. Returns `201`. |
| `PUT /staff/branches/{branchId}/batches` | Assigned staff | Same body as publication. Updates an existing batch. Returns `204`. |
| `POST /staff/branches/{branchId}/batches/pause` | Assigned staff | `batch`. Returns `204`. |
| `POST /staff/branches/{branchId}/bags` | Assigned staff | `details`, `prepared`, `unitPrice`. Returns `201` with `{ "id": "…" }`. |
| `PUT /staff/branches/{branchId}/bags/{bagId}` | Assigned staff | Same body as bag publication. Returns `204`. |
| `POST /staff/branches/{branchId}/bags/{bagId}/pause` | Assigned staff | No body. Returns `204`. |
| `POST /staff/branches/{branchId}/transfers` | Assigned staff | `batch` and `bagId`. Returns `204` when one available unit moves into the bag allocation. The prepared bag count stays the same. |

A `branch` contains `id`, `name`, `address`, `timeZoneId`, `latitude`, and `longitude`. A `batch` contains `barcode` and `expiryDate`. `details` contains `name`, `pickupDate`, `safeCutoff`, and optional `category`, `size`, and `allergenInformation`. Both public offer types include `details`, `pickup` (the date, start, and end), `available`, and `unitPrice`. Individual offers include `batch`, and surprise bags include `id`.

The catalog stores product metadata within the branch inventory transaction. It accepts 1–32 ASCII digits and preserves leading zeros. The staff app uses the catalog metadata for batch publication and asks staff to confirm the expiry date read from the package. Expiry stays on the batch. Previously saved branches load with an empty catalog until staff register products.

Staff batches are returned as `{ key, offer }` and bags as `{ id, offer }`. Each `offer` contains `details`, `stock`, and `paused`. Batch stock includes `total`, `available`, `reserved`, and `unitPrice`. Bag stock includes `available` and `unitPrice`. Transfers include `batch`, `bagId`, and `quantity`. Changes include `recordedAt`, `staffId`, `batch` or `bagId`, `unitPrice`, `available`, and `paused`.

Invalid inputs return `400`. Missing or invalid credentials return `401`, and insufficient permissions return `403`. An unknown branch or an edit or pause of an unknown offer returns `404`. State conflicts, including publication against an unavailable or unsafe pickup window and a transfer that cannot claim stock, return `409`. Each accepted transfer moves one unit. After an interrupted transfer response, refresh inventory before deciding whether to submit another transfer.

See the [reservation and pickup API](reservation-api.md) for customer orders, cancellation, payment outcomes, and staff handover.

## Database conventions for issue #7

- Add a numbered SQL migration in the [migrations directory](../../backend/Nasiba.Api/Migrations/) and register it in the ordered migration list. Keep applied scripts immutable. PostgreSQL serializes startup migrations through a transaction-scoped advisory lock. The schema and the applied migration record commit together. Include a data migration when changing the persisted JSON structure incompatibly.
- The branch row is the concurrency boundary for its inventory. A mutation starts a read-committed transaction and locks the branch row before reading the state or authorizing the staff action. The domain evaluates its rules on the locked state. Updated stock, transfers, and the offer audit commit together. Use this same lock before evaluating or changing inventory in reservation work.
- For issue #7, give reservations, verified payment events, refunds, and handovers durable identities and persist them in the same transaction as their related state transitions. Enforce unique customer request keys within their customer scope, unique provider event and charge identifiers within their provider scope, and one handover per reservation. Return the previously recorded outcome on replay. Preserve the originally confirmed window and price with the reservation.
- Keep provider calls outside database transactions. Persist the corresponding intent and outcome so processing can resume after restart. Exercise rollback, replay, late and duplicate payments, refunds, and concurrent handover against PostgreSQL when issue #7 implements those operations.

The current tests use synthetic identities and a disposable PostgreSQL instance. [Verification and local test setup](testing.md#durable-inventory-api-tests)
