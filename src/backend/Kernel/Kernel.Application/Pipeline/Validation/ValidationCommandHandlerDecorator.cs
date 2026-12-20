using ErrorOr;
using FluentValidation;
using VyatStat.Kernel.Application.Pipeline.Commands;

namespace VyatStat.Kernel.Application.Pipeline.Validation;

// Pipeline step: validates the command or query and calls the handler only when there are no failures.
sealed class ValidationCommandHandlerDecorator<TCommand, TResult>(
    ICommandHandler<TCommand, TResult> inner,
    IEnumerable<IValidator<TCommand>> validators)
    : ICommandHandler<TCommand, TResult>
    where TCommand : ICommand<TResult>
{
    public async Task<ErrorOr<TResult>> Handle(TCommand command, CancellationToken cancellationToken)
    {
        var errors = await ValidationErrors.ValidateAsync(command, validators, cancellationToken);
        if (errors.Count > 0)
        {
            return errors;
        }

        return await inner.Handle(command, cancellationToken);
    }
}
