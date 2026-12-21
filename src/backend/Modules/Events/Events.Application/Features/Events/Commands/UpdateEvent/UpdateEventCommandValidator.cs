using FluentValidation;

namespace VyatStat.Events.Application.Features.Events.Commands.UpdateEvent;

sealed class UpdateEventCommandValidator : AbstractValidator<UpdateEventCommand>
{
    public UpdateEventCommandValidator()
    {
        this.AddNameRules(command => command.Name);
        this.AddDescriptionRules(command => command.Description);
        this.AddScheduleRules(command => command.Schedule);
    }
}
