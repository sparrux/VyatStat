using FluentValidation;

namespace VyatStat.Events.Application.Features.Roles.Commands.CreateRole;

sealed class CreateRoleCommandValidator : AbstractValidator<CreateRoleCommand>
{
    public CreateRoleCommandValidator()
    {
        this.AddRoleNameRules(command => command.Name);
        this.AddRolePermissionsRules(command => command.Permissions);
    }
}
