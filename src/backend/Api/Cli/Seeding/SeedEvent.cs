using VyatStat.Events.Domain.Events;

namespace VyatStat.Api.Cli.Seeding;

/// <summary>A made-up event. The time is the local one in <see cref="TimeZoneId"/>.</summary>
sealed record SeedEvent(string Name, DateTime StartsAt, DateTime EndsAt)
{
    public string Description { get; init; } =
        "Сбор за 20 минут до начала. Список снаряжения и план пришлёт организатор.";

    public string TimeZoneId { get; init; } = SeedEvents.TimeZoneId;

    public bool IsPrivate { get; init; }

    public EventRegistrationPolicy RegistrationPolicy { get; init; } = EventRegistrationPolicy.Manual;

    public bool RegistrationIsOpen { get; init; }

    /// <summary>What the main user has to do with the event.</summary>
    public MainUser User { get; init; } = MainUser.Guest;

    public SeedOutcome Outcome { get; init; } = SeedOutcome.Published;

    /// <summary>How many of the other users are members.</summary>
    public int Members { get; init; }

    /// <summary>How many of the other users wait for a decision.</summary>
    public int Applicants { get; init; }

    /// <summary>Besides the built-in roles there are own ones, given to some of the members.</summary>
    public bool HasOwnRoles { get; init; }
}

enum MainUser
{
    Guest,
    Creator,
    Organizer,

    /// <summary>Has an own role of the event with a part of the rights.</summary>
    Deputy,
    Participant,
    Applicant,
    Rejected,
}

/// <summary>What is done with the event; the time turns a published one into an ongoing or a completed one.</summary>
enum SeedOutcome
{
    Draft,
    Published,
    Cancelled,
}
