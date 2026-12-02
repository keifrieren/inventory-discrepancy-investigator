# 01. Ledger and SQL

**Read** `Program.cs`, `InventoryEndpoints.cs`, and `database/001-ledger.sql` together. Find where the endpoint is registered, where the request is validated, and where the database actually decides whether a receipt is new.

A ledger stores movements. A balance is their sum. This starter stores positive receipts. Later, a migration will allow negative shipments and paired transfers. Keep the rows so a supervisor can explain how the displayed quantity was calculated.

A source reference identifies the business event. Two requests with the same reference can reach the server at the same time. A database unique constraint decides which insertion succeeds. The losing request reads the committed row and checks that its contents match before returning its ID.

**Try** Run the receipt demo from the README. In psql, run

```sql
SELECT warehouse_code, sku, source_reference, quantity_delta
FROM stock_movements
ORDER BY id;

SELECT warehouse_code, sku, sum(quantity_delta) AS balance
FROM stock_movements
GROUP BY warehouse_code, sku;
```

**Explain** Why could a C# check that queries for an existing receipt and then inserts it still race? Which line of the SQL schema protects against that race?
