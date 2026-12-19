using PlantPulse.Domain.Enums;

namespace PlantPulse.Domain.Entities;

/// <summary>An immutable record of one alert transition. Kept for the audit trail.</summary>
public class AlertEvent
{
    // Left empty on purpose: the event is appended, so the store assigns the identity when it
    // is inserted. A pre-filled key makes EF treat a new event as an existing row.
    public Guid Id { get; set; }

    public Guid AlertId { get; set; }

    public AlertEventType Type { get; set; }

    public DateTimeOffset At { get; set; }

    public string Actor { get; set; } = string.Empty;

    public string? Note { get; set; }

    public static AlertEvent Record(Guid alertId, AlertEventType type, DateTimeOffset at, string actor, string? note) =>
        new()
        {
            AlertId = alertId,
            Type = type,
            At = at,
            Actor = actor,
            Note = note
        };
}
