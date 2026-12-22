using FluentValidation;

namespace VyatStat.Events.Application.Features.Events.Commands.CreateEvent;

sealed class CreateEventCommandValidator : AbstractValidator<CreateEventCommand>
{
    public CreateEventCommandValidator()
    {
        this.AddNameRules(command => command.Name);
        this.AddDescriptionRules(command => command.Description);
        this.AddScheduleRules(command => command.Schedule);
    }
}
