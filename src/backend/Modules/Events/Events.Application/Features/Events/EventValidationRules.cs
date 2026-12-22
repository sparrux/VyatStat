using System.Linq.Expressions;
using ErrorOr;
using FluentValidation;
using FluentValidation.Results;
using VyatStat.Events.Domain;
using VyatStat.Events.Domain.Events;

namespace VyatStat.Events.Application.Features.Events;

// Rules of the event form shared by creating and updating (USE_CASES).
static class EventValidationRules
{
    public static void AddNameRules<TCommand>(
        this AbstractValidator<TCommand> validator,
        Expression<Func<TCommand, string>> name) =>
        validator.RuleFor(name)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithErrorCode(EventsErrorCodes.Name.Required)
            .MinimumLength(EventConstraints.NameMinLength).WithErrorCode(EventsErrorCodes.Name.TooShort)
            .MaximumLength(EventConstraints.NameMaxLength).WithErrorCode(EventsErrorCodes.Name.TooLong);

    public static void AddDescriptionRules<TCommand>(
        this AbstractValidator<TCommand> validator,
        Expression<Func<TCommand, string>> description) =>
        validator.RuleFor(description)
            .MaximumLength(EventConstraints.DescriptionMaxLength)
            .WithErrorCode(EventsErrorCodes.Description.TooLong);

    // The domain checks the schedule. It is asked here too, so its errors come together with those of the other fields.
    public static void AddScheduleRules<TCommand>(
        this AbstractValidator<TCommand> validator,
        Expression<Func<TCommand, LocalSchedule>> schedule) =>
        validator.RuleFor(schedule)
            .Cascade(CascadeMode.Stop)
            .NotNull().WithErrorCode(EventsErrorCodes.Schedule.Required)
            .Custom((value, context) =>
            {
                foreach (var error in value.ToSchedule().ErrorsOrEmptyList)
                {
                    context.AddFailure(new ValidationFailure($"{context.PropertyPath}.{FieldOf(error)}", error.Description)
                    {
                        ErrorCode = error.Code,
                    });
                }
            });

    static string FieldOf(Error error) => error.Code switch
    {
        EventsErrorCodes.Schedule.TimeZoneUnknown => nameof(LocalSchedule.TimeZoneId),
        EventsErrorCodes.Schedule.StartsAtInvalid => nameof(LocalSchedule.StartsAt),
        _ => nameof(LocalSchedule.EndsAt),
    };
}
