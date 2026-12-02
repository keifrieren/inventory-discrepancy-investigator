using System.Data;
using System.Globalization;
using System.Net.Http.Headers;
using System.Text;
using System.Text.RegularExpressions;
using Npgsql;

internal static class ReceiptImports
{
    private const int MaxBytes = 256 * 1024;
    private const int MaxRows = 1000;

    // Each match consumes one complete record, including any quoted line breaks.
    private const string Field = """("(?:[^"]|"")*"|[^",\r\n]*)""";
    private static readonly Regex Record = new(
        $@"\G{Field},{Field},{Field},{Field}(?:\r?\n|\z)", RegexOptions.None, TimeSpan.FromSeconds(1));

    public static async Task<IResult> ImportAsync(
        HttpRequest request, NpgsqlDataSource database, CancellationToken cancellationToken)
    {
        if (!MediaTypeHeaderValue.TryParse(request.ContentType, out var mediaType) ||
            !string.Equals(mediaType.MediaType, "text/csv", StringComparison.OrdinalIgnoreCase) ||
            (mediaType.CharSet is string charset &&
             !charset.Trim('"').Equals("utf-8", StringComparison.OrdinalIgnoreCase)))
            return Results.StatusCode(415);

        if (request.ContentLength > MaxBytes)
            return Results.StatusCode(413);

        var bytes = new byte[MaxBytes + 1];
        var length = await request.Body.ReadAtLeastAsync(bytes, bytes.Length, false, cancellationToken);
        if (length > MaxBytes)
            return Results.StatusCode(413);

        string csv;
        try
        {
            csv = new UTF8Encoding(false, true).GetString(bytes, 0, length);
        }
        catch (DecoderFallbackException)
        {
            return Results.BadRequest(new { error = "Expected valid UTF-8." });
        }

        if (csv.StartsWith('\uFEFF'))
            csv = csv[1..];

        var rows = new List<(int Number, ReceiptRequest Receipt)>();
        var position = 0;
        var row = 1;
        try
        {
            var header = Record.Match(csv);
            if (!header.Success || FieldValue(header, 1) != "warehouse" ||
                FieldValue(header, 2) != "sku" || FieldValue(header, 3) != "sourceReference" ||
                FieldValue(header, 4) != "quantity")
                return Results.BadRequest(new { row, error = "Expected warehouse,sku,sourceReference,quantity." });

            position = header.Length;
            while (position < csv.Length)
            {
                row++;
                if (rows.Count == MaxRows)
                    return Results.BadRequest(new { row, error = "Maximum 1000 data rows." });

                var record = Record.Match(csv, position);
                if (!record.Success || !int.TryParse(FieldValue(record, 4), NumberStyles.Integer,
                        CultureInfo.InvariantCulture, out var quantity))
                    return Results.BadRequest(new { row, error = "Expected four CSV fields and an integer quantity." });

                var receipt = new ReceiptRequest(FieldValue(record, 1), FieldValue(record, 2),
                    FieldValue(record, 3), quantity);
                if (!ReceiptWriter.IsValid(receipt) || record.Value.Contains('\0'))
                    return Results.BadRequest(new { row, error = ReceiptWriter.ValidationError });

                rows.Add((row, receipt));
                position += record.Length;
            }
        }
        catch (RegexMatchTimeoutException)
        {
            return Results.BadRequest(new { row, error = "Could not parse CSV record." });
        }

        await using var connection = await database.OpenConnectionAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(IsolationLevel.ReadCommitted, cancellationToken);
        var inserted = 0;
        // A common write order avoids deadlocks between overlapping imports.
        foreach (var (number, receipt) in rows.OrderBy(r => r.Receipt.SourceReference, StringComparer.Ordinal))
        {
            var result = await ReceiptWriter.WriteAsync(receipt, connection, transaction, cancellationToken);
            // Disposal rolls back all prior rows when any row fails.
            if (result.Error is not null)
                return Results.Json(new { row = number, error = result.Error }, statusCode: result.Status);

            if (result.Status == 201)
                inserted++;
        }

        await transaction.CommitAsync(cancellationToken);
        return Results.Ok(new { rowsRead = rows.Count, inserted, duplicates = rows.Count - inserted });
    }

    private static string FieldValue(Match record, int field)
    {
        var value = record.Groups[field].Value;
        return value.StartsWith('"') ? value[1..^1].Replace("\"\"", "\"") : value;
    }
}
