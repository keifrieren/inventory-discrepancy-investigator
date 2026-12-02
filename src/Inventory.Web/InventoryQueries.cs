using Npgsql;

internal sealed class InventoryQueries(NpgsqlDataSource database)
{
    public async Task<long?> GetBalanceAsync(string warehouse, string sku, CancellationToken cancellationToken)
    {
        // Summing the ledger keeps a balance explainable from its source movements.
        await using var command = database.CreateCommand("""
            SELECT COALESCE(SUM(m.quantity_delta), 0)
            FROM warehouses w CROSS JOIN products p
            LEFT JOIN stock_movements m ON m.warehouse_code = w.code AND m.sku = p.sku
            WHERE w.code = $1 AND p.sku = $2
            GROUP BY w.code, p.sku
            """);
        command.Parameters.Add(new NpgsqlParameter { Value = warehouse });
        command.Parameters.Add(new NpgsqlParameter { Value = sku });

        return await command.ExecuteScalarAsync(cancellationToken) is long quantity ? quantity : null;
    }
}
