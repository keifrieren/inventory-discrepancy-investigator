using Npgsql;

internal static class ReceiptWriter
{
    public const string ValidationError = "Provide a warehouse, SKU, source reference of up to 128 characters, and positive quantity.";

    public static bool IsValid(ReceiptRequest request) =>
        !(string.IsNullOrWhiteSpace(request.Warehouse) ||
            string.IsNullOrWhiteSpace(request.Sku) ||
            string.IsNullOrWhiteSpace(request.SourceReference) ||
            request.SourceReference.Length > 128 || request.Quantity <= 0);

    public static async Task<ReceiptWriteResult> WriteAsync(
        ReceiptRequest request, NpgsqlConnection connection, NpgsqlTransaction? transaction,
        CancellationToken cancellationToken)
    {
        // PostgreSQL arbitrates duplicates even when two requests reach the API together.
        await using var insert = new NpgsqlCommand("""
            INSERT INTO stock_movements (warehouse_code, sku, source_reference, quantity_delta)
            VALUES ($1, $2, $3, $4)
            ON CONFLICT (source_reference) DO NOTHING
            RETURNING id
            """, connection, transaction);
        insert.Parameters.Add(new NpgsqlParameter { Value = request.Warehouse });
        insert.Parameters.Add(new NpgsqlParameter { Value = request.Sku });
        insert.Parameters.Add(new NpgsqlParameter { Value = request.SourceReference });
        insert.Parameters.Add(new NpgsqlParameter { Value = request.Quantity });

        try
        {
            if (await insert.ExecuteScalarAsync(cancellationToken) is long movementId)
            {
                return new(201, movementId, null);
            }
        }
        catch (PostgresException error) when (error.SqlState == PostgresErrorCodes.ForeignKeyViolation)
        {
            return new(400, null, "Unknown warehouse or SKU.");
        }

        // The insert waits on a concurrent duplicate. A fresh statement can then see the winner.
        await using var lookup = new NpgsqlCommand("""
            SELECT id, warehouse_code, sku, quantity_delta
            FROM stock_movements
            WHERE source_reference = $1
            """, connection, transaction);
        lookup.Parameters.Add(new NpgsqlParameter { Value = request.SourceReference });
        await using var movement = await lookup.ExecuteReaderAsync(cancellationToken);
        if (!await movement.ReadAsync(cancellationToken) ||
            movement.GetString(1) != request.Warehouse ||
            movement.GetString(2) != request.Sku ||
            movement.GetInt32(3) != request.Quantity)
        {
            return new(409, null, "This source reference belongs to a different receipt.");
        }

        return new(200, movement.GetInt64(0), null);
    }
}

internal sealed record ReceiptWriteResult(int Status, long? MovementId, string? Error);
