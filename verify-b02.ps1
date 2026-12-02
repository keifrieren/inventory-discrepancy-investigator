# Run from the project root against a fresh inventory-import-b02-db container.
param([string]$Dotnet = "$env:LOCALAPPDATA/InventoryBaseline/dotnet/dotnet.exe")

$ErrorActionPreference = 'Stop'
$base = 'http://127.0.0.1:55081'
$db = 'inventory-import-b02-db'
function Sql([string]$Query) {
    $result = docker exec $db psql -v ON_ERROR_STOP=1 -U inventory -d inventory -Atc $Query
    if ($LASTEXITCODE -ne 0) { throw 'SQL check failed' }
    return $result
}

if ((Sql 'SELECT count(*) FROM stock_movements') -ne '0') { throw 'Use an empty B02 ledger.' }
$env:ConnectionStrings__Inventory = 'Host=127.0.0.1;Port=55434;Database=inventory;Username=inventory;Password=inventory-local'
$app = Start-Process $Dotnet -ArgumentList @('src/Inventory.Web/bin/Debug/net10.0/Inventory.Web.dll','--urls',$base) -PassThru -WindowStyle Hidden

function Post([string]$Route, [string]$Type, $Body, [int]$Expected) {
    try {
        $response = Invoke-WebRequest "$base/$Route" -Method Post -UseBasicParsing -ContentType $Type -Body $Body
        $status = [int]$response.StatusCode
    } catch {
        if (!$_.Exception.Response) { throw }
        $status = [int]$_.Exception.Response.StatusCode
    }
    if ($status -ne $Expected) { throw "$Route returned $status, expected $Expected" }
    if ($status -lt 400) { return ($response.Content | ConvertFrom-Json) }
}

try {
    $health = $null
    for ($attempt = 0; $attempt -lt 20; $attempt++) {
        if ($app.HasExited) { throw 'Application exited during startup.' }
        try { $health = Invoke-RestMethod "$base/health/live" -TimeoutSec 2; break }
        catch { Start-Sleep -Milliseconds 250 }
    }
    if ($health.status -ne 'alive') { throw 'Health check failed.' }
    $fixture = [IO.File]::ReadAllBytes((Resolve-Path samples/receipts-with-duplicate.csv))
    $first = Post imports/receipts text/csv $fixture 200
    $replay = Post imports/receipts text/csv $fixture 200
    if ($first.rowsRead -ne 3 -or $first.inserted -ne 2 -or $first.duplicates -ne 1 -or
        $replay.rowsRead -ne 3 -or $replay.inserted -ne 0 -or $replay.duplicates -ne 3) {
        throw 'Import totals mismatch.'
    }
    $conflict = [IO.File]::ReadAllBytes((Resolve-Path samples/receipts-conflicting.csv))
    Post imports/receipts text/csv $conflict 409
    $header = 'warehouse,sku,sourceReference,quantity'
    $quoted = [Text.Encoding]::UTF8.GetBytes(([string][char]0xFEFF + $header + "`r`n" + '"MAIN","DEMO-SKU","basic-receipt-001","30"'))
    $quotedReplay = Post imports/receipts text/csv $quoted 200
    if ($quotedReplay.duplicates -ne 1) { throw 'Quoted BOM replay mismatch.' }

    # A valid escaped quote and an embedded LF must parse before the conflicting receipt is checked.
    $escaped = $header + "`n" + 'MAIN,DEMO-SKU,"000""quoted' + "`n" + 'reference",1' + "`nMAIN,DEMO-SKU,basic-receipt-001,31"
    Post imports/receipts text/csv $escaped 409
    Post imports/receipts text/csv ($header + "`nMAIN,UNKNOWN,unknown-sku,1") 400
    Post imports/receipts text/csv ($header + "`n" + 'MAIN,DEMO-SKU,"broken,1') 400
    Post imports/receipts text/plain $fixture 415
    Post imports/receipts text/csv ([byte[]]::new(262145)) 413
    $ledger = @(Sql 'SELECT source_reference, quantity_delta FROM stock_movements ORDER BY source_reference')
    if (($ledger -join ',') -ne 'basic-receipt-001|30,basic-receipt-002|18') { throw "Unexpected ledger: $ledger" }

    $receipt = '{"warehouse":"MAIN","sku":"DEMO-SKU","sourceReference":"basic-receipt-001","quantity":30}'
    $replayedReceipt = Post receipts application/json $receipt 200
    if ($replayedReceipt.movementId -ne [long](Sql "SELECT id FROM stock_movements WHERE source_reference = 'basic-receipt-001'")) {
        throw 'Single receipt did not replay the imported movement.'
    }
    Post receipts application/json ($receipt.Replace(':30', ':31')) 409

    $count = Post counts application/json (Get-Content -Raw samples/count-short.json) 201
    $case = Invoke-RestMethod "$base/cases/$($count.caseId)"
    $balance = Invoke-RestMethod "$base/warehouses/MAIN/stock/DEMO-SKU"
    if (!$count.caseId -or $case.countId -ne $count.countId -or $case.caseId -ne $count.caseId -or
        $case.status -ne 'Open' -or $case.expectedQuantity -ne 48 -or $case.observedQuantity -ne 36 -or
        $balance.quantity -ne 48 -or (Sql 'SELECT count(*) FROM discrepancy_cases') -ne '1') {
        throw 'Case or balance mismatch.'
    }
    "Import 3/2/1; replay 3/0/3; conflict 409; ledger $($ledger -join ', '); balance 48; case $($case.caseId) Open, expected 48, observed 36."
} finally {
    if (!$app.HasExited) { Stop-Process -Id $app.Id }
}


