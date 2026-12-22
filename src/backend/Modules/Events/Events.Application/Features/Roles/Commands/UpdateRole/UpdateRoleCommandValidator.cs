using FluentValidation;

namespace VyatStat.Events.Application.Features.Roles.Commands.UpdateRole;

sealed class UpdateRoleCommandValidator : AbstractValidator<UpdateRoleCommand>
{
    public UpdateRoleCommandValidator()
    {
        this.AddRoleNameRules(command => command.Name);
        this.AddRolePermissionsRules(command => command.Permissions);
    }
}
