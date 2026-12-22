namespace VyatStat.Events.Domain;

/// <summary>
/// Every error code of the module, <c>Events.&lt;Area&gt;.&lt;Reason&gt;</c>. The codes are part of the API contract:
/// renaming one is a breaking change (API conventions).
/// </summary>
/// <remarks>
/// The class is in the domain and not in the application layer, because the aggregate returns these errors itself.
/// Validation codes are items of the <c>errors</c> list of a <c>400</c> response; the other codes are the <c>code</c>
/// of the response with the status named next to them.
/// </remarks>
public static class EventsErrorCodes
{
    public static class Event
    {
        // 403
        public const string Forbidden = "Events.Event.Forbidden";

        // 404
        public const string NotFound = "Events.Event.NotFound";

        // 409
        public const string NotDraft = "Events.Event.NotDraft";
        public const string StartsInPast = "Events.Event.StartsInPast";
        public const string NotPublished = "Events.Event.NotPublished";
        public const string NotCancellable = "Events.Event.NotCancellable";
        public const string ReadOnly = "Events.Event.ReadOnly";
        public const string OnlyDescriptionEditable = "Events.Event.OnlyDescriptionEditable";
    }

    public static class Registration
    {
        // 404
        public const string NotFound = "Events.Registration.NotFound";

        // 409
        public const string Closed = "Events.Registration.Closed";
        public const string AlreadyMember = "Events.Registration.AlreadyMember";
        public const string AlreadyPending = "Events.Registration.AlreadyPending";
        public const string NotPending = "Events.Registration.NotPending";
    }

    public static class Member
    {
        // 404
        public const string NotFound = "Events.Member.NotFound";
        public const string UserNotFound = "Events.Member.UserNotFound";

        // 409
        public const string AlreadyMember = "Events.Member.AlreadyMember";
        public const string CreatorCannotLeave = "Events.Member.CreatorCannotLeave";

        // Validation
        public const string RolesRequired = "Events.Member.RolesRequired";
    }

    public static class Role
    {
        // 403
        public const string BeyondOwnPermissions = "Events.Role.BeyondOwnPermissions";

        // 404
        public const string NotFound = "Events.Role.NotFound";

        // 409
        public const string NameTaken = "Events.Role.NameTaken";
        public const string BuiltIn = "Events.Role.BuiltIn";
        public const string CreatorFixed = "Events.Role.CreatorFixed";

        // Validation
        public const string NameRequired = "Events.Role.NameRequired";
        public const string NameTooLong = "Events.Role.NameTooLong";
        public const string PermissionsRequired = "Events.Role.PermissionsRequired";
    }

    public static class Name
    {
        // Validation
        public const string Required = "Events.Name.Required";
        public const string TooShort = "Events.Name.TooShort";
        public const string TooLong = "Events.Name.TooLong";
    }

    public static class Description
    {
        // Validation
        public const string TooLong = "Events.Description.TooLong";
    }

    public static class Schedule
    {
        // Validation
        public const string Required = "Events.Schedule.Required";
        public const string TimeZoneUnknown = "Events.Schedule.TimeZoneUnknown";
        public const string StartsAtInvalid = "Events.Schedule.StartsAtInvalid";
        public const string EndsAtInvalid = "Events.Schedule.EndsAtInvalid";
        public const string EndsBeforeStart = "Events.Schedule.EndsBeforeStart";
    }

    // The dates "from" and "to" of the event list.
    public static class Period
    {
        // Validation
        public const string EndsBeforeStart = "Events.Period.EndsBeforeStart";
    }
}
