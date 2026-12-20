using ErrorOr;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;
using Microsoft.Extensions.Time.Testing;
using VyatStat.Kernel.Application;
using VyatStat.Kernel.Application.Pipeline.Commands;

namespace VyatStat.UnitTests.Kernel.Application;

// Handlers are resolved the way an endpoint gets them: from DI after AddHandlers, wrapped in the whole pipeline.
public sealed class PipelineTests : IDisposable
{
    readonly FakeTimeProvider _timeProvider = new();
    readonly HandlerCalls _calls = new();
    readonly ServiceProvider _provider;
    readonly IServiceScope _scope;

    public PipelineTests()
    {
        var services = new ServiceCollection();
        services.AddFakeLogging();
        services.AddSingleton<TimeProvider>(_timeProvider);
        services.AddSingleton(_timeProvider);
        services.AddSingleton(_calls);
        services.AddHandlers(typeof(PipelineTests).Assembly);

        _provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true });
        _scope = _provider.CreateScope();
    }

    static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    FakeLogCollector Logs => _provider.GetFakeLogCollector();

    public void Dispose()
    {
        _scope.Dispose();
        _provider.Dispose();
    }

    [Fact]
    public async Task ValidCommand_Handling_CallsHandlerAndReturnsItsResult()
    {
        var handler = Resolve<ICommandHandler<CreateNote, Guid>>();

        var result = await handler.Handle(new CreateNote("Hike", "secret-code"), CancellationToken);

        result.IsError.ShouldBeFalse();
        result.Value.ShouldBe(CreateNoteHandler.CreatedId);
        _calls.Count.ShouldBe(1);
    }

    [Fact]
    public async Task InvalidCommand_Handling_ReturnsAllValidationErrorsWithoutCallingHandler()
    {
        var handler = Resolve<ICommandHandler<CreateNote, Guid>>();

        var result = await handler.Handle(new CreateNote("", "x"), CancellationToken);

        result.Errors.Select(error => error.Code).ShouldBe(["Notes.Title.Empty", "Notes.Code.TooShort"]);
        result.Errors.ShouldAllBe(error => error.Type == ErrorType.Validation);
        _calls.Count.ShouldBe(0);
    }

    [Fact]
    public async Task CommandWithoutValidators_Handling_CallsHandler()
    {
        var handler = Resolve<ICommandHandler<GetNote, string>>();

        var result = await handler.Handle(new GetNote(Throw: false), CancellationToken);

        result.Value.ShouldBe("note");
        _calls.Count.ShouldBe(1);
    }

    [Fact]
    public async Task CommandWithoutResult_ResolvingShortForm_RunsSamePipeline()
    {
        var handler = Resolve<ICommandHandler<ArchiveNote>>();

        var valid = await handler.Handle(new ArchiveNote(Reason: "done"), CancellationToken);
        var invalid = await handler.Handle(new ArchiveNote(Reason: ""), CancellationToken);

        valid.Value.ShouldBe(Result.Success);
        invalid.FirstError.Code.ShouldBe("Notes.Reason.Empty");
        _calls.Count.ShouldBe(1);
    }

    [Fact]
    public async Task CommandWithoutResult_ResolvingLongForm_RunsSamePipeline()
    {
        var handler = Resolve<ICommandHandler<ArchiveNote, Success>>();

        var invalid = await handler.Handle(new ArchiveNote(Reason: ""), CancellationToken);

        invalid.FirstError.Code.ShouldBe("Notes.Reason.Empty");
        _calls.Count.ShouldBe(0);
    }

    [Fact]
    public async Task SuccessfulCommand_Handling_LogsInformationWithNameAndDuration()
    {
        var handler = Resolve<ICommandHandler<CreateNote, Guid>>();

        await handler.Handle(new CreateNote("Hike", "secret-code"), CancellationToken);

        var record = Logs.LatestRecord;
        record.Level.ShouldBe(LogLevel.Information);
        // ILogger<T> names a nested type with dots, not with '+'.
        record.Category.ShouldBe(typeof(CreateNote).FullName!.Replace('+', '.'));
        record.Message.ShouldBe("CreateNote handled in 25.0 ms");
    }

    [Fact]
    public async Task CommandWithErrors_Handling_LogsWarningWithErrorCodes()
    {
        var handler = Resolve<ICommandHandler<CreateNote, Guid>>();

        await handler.Handle(new CreateNote("", "x"), CancellationToken);

        var record = Logs.LatestRecord;
        record.Level.ShouldBe(LogLevel.Warning);
        record.Message.ShouldContain("CreateNote failed");
        record.Message.ShouldContain("Notes.Title.Empty, Notes.Code.TooShort");
    }

    [Fact]
    public async Task CommandWithSecret_Handling_DoesNotLogCommandContents()
    {
        var handler = Resolve<ICommandHandler<CreateNote, Guid>>();

        await handler.Handle(new CreateNote("Hike", "secret-code"), CancellationToken);
        await handler.Handle(new CreateNote("", "secret-x"), CancellationToken);

        Logs.GetSnapshot().ShouldAllBe(record => !record.Message.Contains("secret"));
    }

    [Fact]
    public async Task ThrowingHandler_Handling_LogsErrorAndRethrowsSameException()
    {
        var handler = Resolve<ICommandHandler<GetNote, string>>();

        var exception = await Should.ThrowAsync<InvalidOperationException>(
            () => handler.Handle(new GetNote(Throw: true), CancellationToken));

        exception.Message.ShouldBe(GetNoteHandler.FailureMessage);
        var record = Logs.LatestRecord;
        record.Level.ShouldBe(LogLevel.Error);
        record.Exception.ShouldBeSameAs(exception);
        record.Message.ShouldContain("GetNote threw an exception");
    }

    [Fact]
    public async Task CancelledRequest_Handling_DoesNotLogError()
    {
        var handler = Resolve<ICommandHandler<WaitForNote, Success>>();
        using var cancellation = new CancellationTokenSource();
        await cancellation.CancelAsync();

        await Should.ThrowAsync<OperationCanceledException>(
            () => handler.Handle(new WaitForNote(), cancellation.Token));

        Logs.GetSnapshot().ShouldNotContain(record => record.Level == LogLevel.Error);
    }

    [Fact]
    public void SecondHandlerForSameCommand_AddingHandlers_Throws()
    {
        var services = new ServiceCollection();
        services.AddScoped<ICommandHandler<CreateNote, Guid>, CreateNoteHandler>();

        Should.Throw<InvalidOperationException>(() => services.AddHandlers(typeof(PipelineTests).Assembly));
    }

    [Fact]
    public void NoTimeProvider_AddingHandlers_RegistersSystemTimeProvider()
    {
        var services = new ServiceCollection();

        services.AddHandlers(typeof(PipelineTests).Assembly);

        using var provider = services.BuildServiceProvider();
        provider.GetRequiredService<TimeProvider>().ShouldBeSameAs(TimeProvider.System);
    }

    [Fact]
    public void RegisteredTimeProvider_AddingHandlers_KeepsIt()
    {
        _scope.ServiceProvider.GetRequiredService<TimeProvider>().ShouldBeSameAs(_timeProvider);
    }

    [Fact]
    public void InternalValidator_AddingHandlers_IsRegisteredAsScoped()
    {
        var validators = _scope.ServiceProvider.GetServices<IValidator<CreateNote>>();

        validators.ShouldHaveSingleItem().ShouldBeOfType<CreateNoteValidator>();
    }

    T Resolve<T>()
        where T : notnull => _scope.ServiceProvider.GetRequiredService<T>();

    sealed class HandlerCalls
    {
        public int Count { get; private set; }

        public void Add() => Count++;
    }

    sealed record CreateNote(string Title, string Code) : ICommand<Guid>;

    sealed class CreateNoteHandler(HandlerCalls calls, FakeTimeProvider timeProvider)
        : ICommandHandler<CreateNote, Guid>
    {
        public static readonly Guid CreatedId = Guid.CreateVersion7();

        public Task<ErrorOr<Guid>> Handle(CreateNote command, CancellationToken cancellationToken)
        {
            calls.Add();
            timeProvider.Advance(TimeSpan.FromMilliseconds(25));

            return Task.FromResult<ErrorOr<Guid>>(CreatedId);
        }
    }

    sealed class CreateNoteValidator : AbstractValidator<CreateNote>
    {
        public CreateNoteValidator()
        {
            RuleFor(command => command.Title).NotEmpty().WithErrorCode("Notes.Title.Empty");
            RuleFor(command => command.Code).MinimumLength(6).WithErrorCode("Notes.Code.TooShort");
        }
    }

    sealed record GetNote(bool Throw) : ICommand<string>;

    sealed class GetNoteHandler(HandlerCalls calls) : ICommandHandler<GetNote, string>
    {
        public const string FailureMessage = "Storage is down.";

        public Task<ErrorOr<string>> Handle(GetNote command, CancellationToken cancellationToken)
        {
            calls.Add();

            return command.Throw
                ? throw new InvalidOperationException(FailureMessage)
                : Task.FromResult<ErrorOr<string>>("note");
        }
    }

    sealed record ArchiveNote(string Reason) : ICommand;

    sealed class ArchiveNoteHandler(HandlerCalls calls) : ICommandHandler<ArchiveNote>
    {
        public Task<ErrorOr<Success>> Handle(ArchiveNote command, CancellationToken cancellationToken)
        {
            calls.Add();

            return Task.FromResult<ErrorOr<Success>>(Result.Success);
        }
    }

    sealed class ArchiveNoteValidator : AbstractValidator<ArchiveNote>
    {
        public ArchiveNoteValidator()
        {
            RuleFor(command => command.Reason).NotEmpty().WithErrorCode("Notes.Reason.Empty");
        }
    }

    sealed record WaitForNote : ICommand;

    sealed class WaitForNoteHandler : ICommandHandler<WaitForNote>
    {
        public async Task<ErrorOr<Success>> Handle(WaitForNote command, CancellationToken cancellationToken)
        {
            await Task.Delay(Timeout.Infinite, cancellationToken);

            return Result.Success;
        }
    }
}
