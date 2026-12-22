using System.Linq.Expressions;
using FluentValidation;
using VyatStat.Events.Domain;
using VyatStat.Events.Domain.Events;

namespace VyatStat.Events.Application.Features.Roles;

// Rules of the role form shared by creating and updating (USE_CASES).
static class RoleValidationRules
{
    public static void AddRoleNameRules<TCommand>(
        this AbstractValidator<TCommand> validator,
        Expression<Func<TCommand, string>> name) =>
        validator.RuleFor(name)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithErrorCode(EventsErrorCodes.Role.NameRequired)
            .MaximumLength(EventConstraints.RoleNameMaxLength).WithErrorCode(EventsErrorCodes.Role.NameTooLong);

    // [JsonRequired] lets an explicit null through.
    public static void AddRolePermissionsRules<TCommand>(
        this AbstractValidator<TCommand> validator,
        Expression<Func<TCommand, EventPermissions>> permissions) =>
        validator.RuleFor(permissions)
            .NotNull().WithErrorCode(EventsErrorCodes.Role.PermissionsRequired);
}
