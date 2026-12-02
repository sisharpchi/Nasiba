CREATE TABLE branch_inventory (
    branch_id uuid PRIMARY KEY,
    state jsonb NOT NULL CHECK (jsonb_typeof(state) = 'object')
);
