using Npgsql;

internal static class InventoryEndpoints
{
    public static async Task<IResult> RecordReceiptAsync(
        ReceiptRequest request, NpgsqlDataSource database, CancellationToken cancellationToken)
    {
        if (!ReceiptWriter.IsValid(request))
            return Results.BadRequest(new { error = ReceiptWriter.ValidationError });

        await using var connection = await database.OpenConnectionAsync(cancellationToken);
        var result = await ReceiptWriter.WriteAsync(request, connection, null, cancellationToken);
        return result.Error is null
            ? Results.Json(new { movementId = result.MovementId }, statusCode: result.Status)
            : Results.Json(new { error = result.Error }, statusCode: result.Status);
    }

    public static async Task<IResult> GetBalanceAsync(
        string warehouse, string sku, InventoryQueries inventory, CancellationToken cancellationToken)
    {
        return await inventory.GetBalanceAsync(warehouse, sku, cancellationToken) is long quantity
            ? Results.Ok(new { warehouse, sku, quantity })
            : Results.NotFound();
    }
}

internal sealed record ReceiptRequest(string Warehouse, string Sku, string SourceReference, int Quantity);

