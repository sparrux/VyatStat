using FluentValidation;

namespace VyatStat.Identity.Application.Features.Users.Commands.UpdateCurrentUser;

sealed class UpdateCurrentUserCommandValidator : AbstractValidator<UpdateCurrentUserCommand>
{
    public UpdateCurrentUserCommandValidator()
    {
        this.AddNicknameRules(command => command.Nickname);
    }
}
