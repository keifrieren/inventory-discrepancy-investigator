BEGIN;

CREATE TABLE IF NOT EXISTS physical_counts (
    id bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    warehouse_code text NOT NULL REFERENCES warehouses (code),
    sku text NOT NULL REFERENCES products (sku),
    count_reference text NOT NULL UNIQUE,
    expected_quantity bigint NOT NULL CHECK (expected_quantity >= 0),
    observed_quantity integer NOT NULL CHECK (observed_quantity >= 0),
    recorded_at timestamptz NOT NULL DEFAULT statement_timestamp()
);

CREATE TABLE IF NOT EXISTS discrepancy_cases (
    id bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    count_id bigint NOT NULL UNIQUE REFERENCES physical_counts (id),
    status text NOT NULL DEFAULT 'Open'
);

COMMIT;
