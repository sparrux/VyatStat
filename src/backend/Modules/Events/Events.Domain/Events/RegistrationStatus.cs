namespace VyatStat.Events.Domain.Events;

/// <summary>The status of one application, unlike <see cref="EventRegistrationStatus"/> of the event.</summary>
public enum RegistrationStatus
{
    Pending,
    Approved,
    Rejected,

    /// <summary>Withdrawn by the applicant.</summary>
    Cancelled,
}
