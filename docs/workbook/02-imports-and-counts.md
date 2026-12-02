# 02. Imports, physical counts, and cases

**Read** the import and count contracts in [Basic Requirements](../BASIC_REQUIREMENTS.md). Open the fixtures before looking at any implementation.

The file has three receipt rows with quantities 30, 18, and 30. The first and third refer to the same delivery. The correct balance is 48. The second fixture contains one valid new receipt followed by an incompatible duplicate. If the request fails, even the valid receipt must be rolled back.

A physical count captures what a person saw. Save that value beside the ledger balance observed by the API at the time. The values explain why the case opened even after later imports change the current balance. In the first demo, expected is 48, observed is 36, and the shortage is 12.

**Try** Predict the database rows after each step of the acceptance table. Once the endpoints exist, run a clean demo, send the same count twice, post a fresh receipt, and send the original count again. Compare the case and live balance.

**Explain** What would an operator see if a historical case recalculated its expected quantity from today's stock? Why should the case and count commit together?

## Manual API walkthrough after T3 Code implements the endpoints

On Windows, use `curl.exe` if PowerShell resolves `curl` to an alias. Run from the project root against a fresh demo database.

```powershell
curl.exe -i -H "Content-Type: text/csv" --data-binary "@samples/receipts-with-duplicate.csv" http://127.0.0.1:5080/imports/receipts
curl.exe -i -H "Content-Type: text/csv" --data-binary "@samples/receipts-with-duplicate.csv" http://127.0.0.1:5080/imports/receipts
curl.exe -i -H "Content-Type: text/csv" --data-binary "@samples/receipts-conflicting.csv" http://127.0.0.1:5080/imports/receipts
curl.exe -i http://127.0.0.1:5080/warehouses/MAIN/stock/DEMO-SKU
curl.exe -i -H "Content-Type: application/json" --data-binary "@samples/count-short.json" http://127.0.0.1:5080/counts
curl.exe -i -H "Content-Type: application/json" --data-binary "@samples/count-matched.json" http://127.0.0.1:5080/counts
```

Open `GET /cases/{id}` using the `caseId` returned by the short count. Use an isolated database if you already ran the original receipt walkthrough.
