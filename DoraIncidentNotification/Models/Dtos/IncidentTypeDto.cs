namespace DoraIncidentNotification.Models.Dtos;

/// <summary>Maps to schema $defs.IncidentType (incident.incidentType).</summary>
public sealed class IncidentTypeDto
{
    public List<string>? IncidentClassification { get; set; }

    public string? OtherIncidentClassification { get; set; }

    public List<string>? ThreatTechniques { get; set; }

    public string? OtherThreatTechniques { get; set; }

    public string? IndicatorsOfCompromise { get; set; }
}
