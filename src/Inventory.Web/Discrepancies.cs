using System.Data;
using Npgsql;

internal sealed class Discrepancies(NpgsqlDataSource database)
{
    public async Task<CountResult> RecordAsync(CountRequest input, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(input.Warehouse) || string.IsNullOrWhiteSpace(input.Sku) ||
            string.IsNullOrWhiteSpace(input.CountReference) || input.CountReference.Length > 128 ||
            input.ObservedQuantity is null or < 0)
        {
            return new(CountOutcome.Invalid, null, "Enter a warehouse, SKU, count reference of up to 128 characters, and a non-negative quantity.");
        }

        await using var connection = await database.OpenConnectionAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(IsolationLevel.ReadCommitted, cancellationToken);
        // Read the total and write the count in one statement snapshot. Open the case in the same transaction.
        await using var insert = new NpgsqlCommand("""
            WITH inserted AS (
                INSERT INTO physical_counts
                    (warehouse_code, sku, count_reference, expected_quantity, observed_quantity)
                SELECT $1, $2, $3, COALESCE(SUM(m.quantity_delta), 0), $4
                FROM warehouses w CROSS JOIN products p
                LEFT JOIN stock_movements m ON m.warehouse_code = w.code AND m.sku = p.sku
                WHERE w.code = $1 AND p.sku = $2
                GROUP BY w.code, p.sku
                ON CONFLICT (count_reference) DO NOTHING
                RETURNING id, expected_quantity, observed_quantity
            ), opened AS (
                INSERT INTO discrepancy_cases (count_id)
                SELECT id FROM inserted WHERE expected_quantity <> observed_quantity
                RETURNING id, count_id
            )
            SELECT i.id, i.expected_quantity, i.observed_quantity, o.id
            FROM inserted i LEFT JOIN opened o ON o.count_id = i.id
            """, connection, transaction);
        insert.Parameters.Add(new NpgsqlParameter { Value = input.Warehouse });
        insert.Parameters.Add(new NpgsqlParameter { Value = input.Sku });
        insert.Parameters.Add(new NpgsqlParameter { Value = input.CountReference });
        insert.Parameters.Add(new NpgsqlParameter { Value = input.ObservedQuantity.Value });

        CountSnapshot? created = null;
        await using (var reader = await insert.ExecuteReaderAsync(cancellationToken))
        {
            if (await reader.ReadAsync(cancellationToken))
                created = ReadCount(reader);
        }

        if (created is not null)
        {
            await transaction.CommitAsync(cancellationToken);
            return new(CountOutcome.Created, created);
        }

        // A new READ COMMITTED statement can see the transaction that won a concurrent insert.
        await using var lookup = new NpgsqlCommand("""
            SELECT p.id, p.expected_quantity, p.observed_quantity, c.id, p.warehouse_code, p.sku
            FROM physical_counts p LEFT JOIN discrepancy_cases c ON c.count_id = p.id
            WHERE p.count_reference = $1
            """, connection, transaction);
        lookup.Parameters.Add(new NpgsqlParameter { Value = input.CountReference });
        await using var existing = await lookup.ExecuteReaderAsync(cancellationToken);
        if (!await existing.ReadAsync(cancellationToken))
            return new(CountOutcome.Invalid, null, "Unknown warehouse or SKU.");

        var snapshot = ReadCount(existing);
        return existing.GetString(4) == input.Warehouse && existing.GetString(5) == input.Sku &&
            snapshot.ObservedQuantity == input.ObservedQuantity
            ? new(CountOutcome.Replayed, snapshot)
            : new(CountOutcome.Conflict, null, "This count reference belongs to a different physical count.");
    }

    public async Task<List<CaseSummary>> ListCasesAsync(CancellationToken cancellationToken)
    {
        await using var command = database.CreateCommand(CaseSelect + """
            
            ORDER BY abs(p.expected_quantity - p.observed_quantity) DESC, c.id DESC
            LIMIT 100
            """);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var cases = new List<CaseSummary>();
        while (await reader.ReadAsync(cancellationToken))
            cases.Add(ReadCase(reader));
        return cases;
    }

    public async Task<CaseSummary?> GetCaseAsync(long id, CancellationToken cancellationToken)
    {
        await using var command = database.CreateCommand(CaseSelect + " WHERE c.id = $1");
        command.Parameters.Add(new NpgsqlParameter { Value = id });
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? ReadCase(reader) : null;
    }

    private const string CaseSelect = """
        SELECT c.id, p.id, p.warehouse_code, p.sku, c.status,
               p.expected_quantity, p.observed_quantity, p.recorded_at
        FROM discrepancy_cases c JOIN physical_counts p ON p.id = c.count_id
        """;

    private static CountSnapshot ReadCount(NpgsqlDataReader reader) =>
        new(reader.GetInt64(0), reader.GetInt64(1), reader.GetInt32(2),
            reader.IsDBNull(3) ? null : reader.GetInt64(3));

    private static CaseSummary ReadCase(NpgsqlDataReader reader) =>
        new(reader.GetInt64(0), reader.GetInt64(1), reader.GetString(2), reader.GetString(3),
            reader.GetString(4), reader.GetInt64(5), reader.GetInt32(6), reader.GetDateTime(7));
}

internal sealed record CountRequest(string Warehouse, string Sku, string CountReference, int? ObservedQuantity);
internal sealed record CountSnapshot(long CountId, long ExpectedQuantity, int ObservedQuantity, long? CaseId);
internal sealed record CaseSummary(long CaseId, long CountId, string Warehouse, string Sku, string Status,
    long ExpectedQuantity, int ObservedQuantity, DateTime RecordedAt);
internal enum CountOutcome { Created, Replayed, Conflict, Invalid }
internal sealed record CountResult(CountOutcome Outcome, CountSnapshot? Snapshot, string? Error = null);
