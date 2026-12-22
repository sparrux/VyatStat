using ErrorOr;

namespace VyatStat.Events.Domain.Events;

public static class RoleErrors
{
    public static readonly Error BeyondOwnPermissions = Error.Forbidden(
        code: EventsErrorCodes.Role.BeyondOwnPermissions,
        description: "The user can give and take away only the rights they have.");

    public static readonly Error NotFound = Error.NotFound(
        code: EventsErrorCodes.Role.NotFound,
        description: "The event has no such role.");

    public static readonly Error NameTaken = Error.Conflict(
        code: EventsErrorCodes.Role.NameTaken,
        description: "The event already has a role with this name.");

    public static readonly Error BuiltIn = Error.Conflict(
        code: EventsErrorCodes.Role.BuiltIn,
        description: "A built-in role cannot be renamed or deleted.");

    public static readonly Error CreatorFixed = Error.Conflict(
        code: EventsErrorCodes.Role.CreatorFixed,
        description: "The creator role cannot be changed, given or taken away.");
}
