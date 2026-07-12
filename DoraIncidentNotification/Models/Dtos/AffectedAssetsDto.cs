namespace DoraIncidentNotification.Models.Dtos;

/// <summary>Maps to schema $defs.AffectedAssets (impactAssessment.affectedAssets).</summary>
public sealed class AffectedAssetsDto
{
    public NumberPercentageDto? AffectedClients { get; set; }

    public NumberPercentageDto? AffectedFinancialCounterparts { get; set; }

    public NumberPercentageDto? AffectedTransactions { get; set; }

    public double? ValueOfAffectedTransactions { get; set; }

    public List<string>? NumbersActualEstimate { get; set; }
}
