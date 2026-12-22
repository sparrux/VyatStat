namespace VyatStat.Events.Domain.Events;

/// <summary>
/// Limits of the event data (USE_CASES, "Создание и управление мероприятиями"): the validators and the EF
/// configuration use the same values.
/// </summary>
public static class EventConstraints
{
    public const int NameMinLength = 3;
    public const int NameMaxLength = 100;

    /// <summary>The description is optional: an event without one has an empty string.</summary>
    public const int DescriptionMaxLength = 10_000;

    public const int RoleNameMaxLength = 50;
}
