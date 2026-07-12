namespace DoraIncidentNotification.Models;

/// <summary>One row of the regulatory deadline compliance panel (spec follow-up: UE 2025/302 reporting-chain time limits).</summary>
public sealed record DeadlineStatus(string Label, bool IsAvailable, bool IsOverdue, string DisplayText)
{
    /// <summary>A gap with no fixed regulatory limit (detection-to-classification): shown for information only, never flagged overdue.</summary>
    public static DeadlineStatus Informational(string label, DateTime? start, DateTime? end, string note, string waitingText)
    {
        if (start is null)
        {
            return new DeadlineStatus(label, false, false, waitingText);
        }

        return end is null
            ? new DeadlineStatus(label, true, false, $"En cours depuis {FormatSpan(DateTime.UtcNow - start.Value)}. {note}")
            : new DeadlineStatus(label, true, false, $"Écart observé : {FormatSpan(end.Value - start.Value)}. {note}");
    }

    /// <summary>A gap with a fixed regulatory limit: shows a live countdown until "end" is known, then the actual on-time/overdue outcome.</summary>
    public static DeadlineStatus Bounded(string label, DateTime? start, DateTime? end, TimeSpan limit, DateTime now, string waitingText)
    {
        if (start is null)
        {
            return new DeadlineStatus(label, false, false, waitingText);
        }

        var deadline = start.Value + limit;

        if (end is not null)
        {
            var actual = end.Value - start.Value;
            var overdue = end.Value > deadline;
            return new DeadlineStatus(label, true, overdue,
                overdue
                    ? $"Délai dépassé : transmis {FormatSpan(actual)} après (limite {FormatSpan(limit)})."
                    : $"Respecté : transmis {FormatSpan(actual)} après (limite {FormatSpan(limit)}).");
        }

        var remaining = deadline - now;
        return new DeadlineStatus(label, true, remaining < TimeSpan.Zero,
            remaining >= TimeSpan.Zero
                ? $"Délai restant : {FormatSpan(remaining)} (limite {FormatSpan(limit)})."
                : $"Délai dépassé de {FormatSpan(-remaining)} (limite {FormatSpan(limit)}).");
    }

    private static string FormatSpan(TimeSpan span)
    {
        var magnitude = span.Duration();
        if (magnitude.TotalDays >= 1)
        {
            return $"{(int)magnitude.TotalDays} j {magnitude.Hours} h";
        }

        if (magnitude.TotalHours >= 1)
        {
            return $"{(int)magnitude.TotalHours} h {magnitude.Minutes} min";
        }

        return $"{magnitude.Minutes} min";
    }
}
