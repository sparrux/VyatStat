using FluentValidation;
using VyatStat.Events.Domain;

namespace VyatStat.Events.Application.Features.Members.Commands.AssignRoles;

sealed class AssignRolesCommandValidator : AbstractValidator<AssignRolesCommand>
{
    public AssignRolesCommandValidator()
    {
        // The domain checks it too, but only here the error names the field.
        RuleFor(command => command.RoleIds)
            .NotEmpty().WithErrorCode(EventsErrorCodes.Member.RolesRequired);
    }
}
