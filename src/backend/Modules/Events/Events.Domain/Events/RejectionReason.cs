namespace VyatStat.Events.Domain.Events;

/// <summary>Why an application was rejected.</summary>
public enum RejectionReason
{
    ByOrganizer,
    EventStarted,
    EventCancelled,
}
