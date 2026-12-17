namespace freshTrace_new_.Services;

public sealed record BatchTraceRecord(
    string BatchCode,
    string FarmOfOrigin,
    string HarvestDetails,
    string ProcessingHistory,
    string QualityResults,
    string ShipmentJourney,
    string OwnershipChain);

public sealed class BatchTraceStore
{
    private static readonly IReadOnlyDictionary<string, BatchTraceRecord> RegisteredBatches =
        new Dictionary<string, BatchTraceRecord>(StringComparer.OrdinalIgnoreCase)
        {
            ["FT-2041"] = new(
                "FT-2041",
                "Green Valley Farm, Karnataka",
                "12 Dec 2026, hand-picked",
                "Washed, sorted and packed",
                "Passed, Grade A",
                "3 checkpoints logged",
                "Farmer, distributor, retailer")
        };

    public BatchTraceRecord? Find(string batchCode)
    {
        return RegisteredBatches.TryGetValue(batchCode.Trim(), out var record) ? record : null;
    }
}
