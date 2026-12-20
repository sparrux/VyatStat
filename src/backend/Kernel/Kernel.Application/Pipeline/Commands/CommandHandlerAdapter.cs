using ErrorOr;

namespace VyatStat.Kernel.Application.Pipeline.Commands;

// Lets an endpoint inject the short form ICommandHandler<TCommand> (ADR-012): delegates to the decorated
// ICommandHandler<TCommand, Success>, so the pipeline runs the same way for both forms.
sealed class CommandHandlerAdapter<TCommand>(ICommandHandler<TCommand, Success> inner) : ICommandHandler<TCommand>
    where TCommand : ICommand
{
    public Task<ErrorOr<Success>> Handle(TCommand command, CancellationToken cancellationToken) =>
        inner.Handle(command, cancellationToken);
}
