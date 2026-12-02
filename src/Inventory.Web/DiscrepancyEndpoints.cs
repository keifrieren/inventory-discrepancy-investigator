internal static class DiscrepancyEndpoints
{
    public static async Task<IResult> RecordCountAsync(
        CountRequest input, Discrepancies discrepancies, CancellationToken cancellationToken)
    {
        var result = await discrepancies.RecordAsync(input, cancellationToken);
        return result.Outcome switch
        {
            CountOutcome.Created => Results.Json(result.Snapshot, statusCode: StatusCodes.Status201Created),
            CountOutcome.Replayed => Results.Ok(result.Snapshot),
            CountOutcome.Conflict => Results.Conflict(new { error = result.Error }),
            _ => Results.BadRequest(new { error = result.Error })
        };
    }

    public static async Task<IResult> GetCaseAsync(
        long id, Discrepancies discrepancies, CancellationToken cancellationToken) =>
        await discrepancies.GetCaseAsync(id, cancellationToken) is { } item
            ? Results.Ok(item)
            : Results.NotFound();
}
