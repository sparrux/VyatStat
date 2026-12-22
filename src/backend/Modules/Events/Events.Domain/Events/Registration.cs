using VyatStat.Kernel.Domain;

namespace VyatStat.Events.Domain.Events;

/// <summary>
/// An application of a user to take part in the event. It is resolved once; a new attempt is a new application.
/// </summary>
public sealed class Registration : Entity
{
    internal Registration(Guid userId, DateTimeOffset createdAt)
    {
        UserId = userId;
        CreatedAt = createdAt;
    }

    /// <summary>The user from the Identity module.</summary>
    public Guid UserId { get; private set; }

    public RegistrationStatus Status { get; private set; } = RegistrationStatus.Pending;

    public DateTimeOffset CreatedAt { get; private set; }

    /// <summary>When the application was approved, rejected or cancelled; null while it is pending.</summary>
    public DateTimeOffset? ResolvedAt { get; private set; }

    /// <summary>Set only for a rejected application.</summary>
    public RejectionReason? RejectionReason { get; private set; }

    public bool IsPending => Status == RegistrationStatus.Pending;

    internal void Approve(DateTimeOffset now) => Resolve(RegistrationStatus.Approved, now);

    internal void Cancel(DateTimeOffset now) => Resolve(RegistrationStatus.Cancelled, now);

    internal void Reject(RejectionReason reason, DateTimeOffset now)
    {
        Resolve(RegistrationStatus.Rejected, now);
        RejectionReason = reason;
    }

    void Resolve(RegistrationStatus status, DateTimeOffset now)
    {
        if (!IsPending)
        {
            throw new InvalidOperationException($"Registration {Id} is already {Status}.");
        }

        Status = status;
        ResolvedAt = now;
    }
}
