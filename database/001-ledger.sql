BEGIN;

CREATE TABLE warehouses (
    code text PRIMARY KEY
);

CREATE TABLE products (
    sku text PRIMARY KEY
);

-- The unique source reference identifies one receipt across requests and imports.
CREATE TABLE stock_movements (
    id bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    warehouse_code text NOT NULL REFERENCES warehouses (code),
    sku text NOT NULL REFERENCES products (sku),
    source_reference text NOT NULL UNIQUE,
    quantity_delta integer NOT NULL CHECK (quantity_delta > 0),
    recorded_at timestamptz NOT NULL DEFAULT now()
);

INSERT INTO warehouses (code) VALUES ('MAIN');
INSERT INTO products (sku) VALUES ('DEMO-SKU');

COMMIT;
