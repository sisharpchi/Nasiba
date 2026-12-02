CREATE TABLE click_shop_preparations (
    prepare_id bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    service_id bigint NOT NULL,
    click_transaction_id bigint NOT NULL,
    reservation_id uuid NOT NULL REFERENCES reservations (reservation_id),
    amount numeric NOT NULL CHECK (amount > 0),
    completion_error integer CHECK (completion_error IN (0, -9)),
    UNIQUE (service_id, click_transaction_id)
);
