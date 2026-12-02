using Inventory.Web.Components;
using MudBlazor.Services;
using Npgsql;

var builder = WebApplication.CreateBuilder(args);
var connectionString = builder.Configuration.GetConnectionString("Inventory")
    ?? throw new InvalidOperationException("Set the Inventory connection string.");

builder.Services.AddSingleton(_ => NpgsqlDataSource.Create(connectionString));
builder.Services.AddSingleton<InventoryQueries>();
builder.Services.AddSingleton<Discrepancies>();
builder.Services.AddRazorComponents().AddInteractiveServerComponents();
builder.Services.AddMudServices();

var app = builder.Build();
app.UseAntiforgery();
app.MapStaticAssets();
app.MapGet("/health/live", () => Results.Ok(new { status = "alive" }));
app.MapPost("/receipts", InventoryEndpoints.RecordReceiptAsync);
app.MapPost("/imports/receipts", ReceiptImports.ImportAsync);
app.MapGet("/warehouses/{warehouse}/stock/{sku}", InventoryEndpoints.GetBalanceAsync);
app.MapPost("/counts", DiscrepancyEndpoints.RecordCountAsync);
app.MapGet("/cases/{id:long}", DiscrepancyEndpoints.GetCaseAsync);
app.MapRazorComponents<App>().AddInteractiveServerRenderMode();
app.Run();

