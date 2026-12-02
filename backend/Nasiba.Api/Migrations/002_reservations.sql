CREATE TABLE reservations (
    reservation_id uuid PRIMARY KEY,
    branch_id uuid NOT NULL REFERENCES branch_inventory (branch_id),
    customer_id uuid NOT NULL,
    request_id uuid NOT NULL,
    state jsonb NOT NULL CHECK (jsonb_typeof(state) = 'object'),
    UNIQUE (customer_id, request_id)
);
CREATE INDEX reservations_branch_idx ON reservations (branch_id);
CREATE UNIQUE INDEX reservations_pickup_token_idx ON reservations ((state ->> 'PickupToken'));

CREATE TABLE reservation_provider_keys (
    provider text NOT NULL,
    kind text NOT NULL CHECK (kind IN ('charge', 'event')),
    provider_key text NOT NULL,
    reservation_id uuid NOT NULL REFERENCES reservations (reservation_id),
    PRIMARY KEY (provider, kind, provider_key)
);

CREATE TABLE offer_safety_incidents (
    incident_id uuid PRIMARY KEY,
    branch_id uuid NOT NULL REFERENCES branch_inventory (branch_id),
    state jsonb NOT NULL CHECK (jsonb_typeof(state) = 'object')
);

CREATE TABLE reservation_notification_intents (
    reservation_id uuid NOT NULL REFERENCES reservations (reservation_id),
    kind text NOT NULL CHECK (kind IN ('Ready', 'BranchCancellation')),
    PRIMARY KEY (reservation_id, kind)
);
