using System.Text.Json.Serialization;

namespace DoraIncidentNotification.Models.Dtos;

/// <summary>
/// Maps to schema $defs.Entity. Used for submittingEntity, affectedEntity[], ultimateParentUndertaking.
/// Property order matches the oracle sample (see IncidentDto for why property order is kept aligned at all).
/// </summary>
public sealed class EntityDto
{
    public string? EntityType { get; set; }

    public string? Name { get; set; }

    [JsonPropertyName("LEI")]
    public string? Lei { get; set; }

    public string? Code { get; set; }

    public List<string>? AffectedEntityType { get; set; }
}
