namespace DoraIncidentNotification.Models.Dtos;

/// <summary>Maps to schema $defs.Contact. Used for primaryContact and secondaryContact.</summary>
public sealed class ContactDto
{
    public string? Name { get; set; }

    public string? Email { get; set; }

    public string? Phone { get; set; }
}
