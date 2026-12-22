using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Time.Testing;
using VyatStat.Events.Application.Features.Events;
using VyatStat.Events.Domain.Events;
using VyatStat.Events.Infrastructure;
using VyatStat.Events.Infrastructure.BackgroundJobs;
using VyatStat.Events.Infrastructure.Persistence;
using VyatStat.Identity.Contracts;
using VyatStat.Kernel.Application;
using VyatStat.Kernel.Infrastructure;

namespace VyatStat.IntegrationTests.Events;

// Has its own database: the job changes every due event it finds, including those of other tests.
public sealed class EventTransitionsJobTests(PostgresFixture postgres) : IAsyncLifetime
{
    static readonly DateTimeOffset _createdAt = new(2027, 1, 1, 12, 0, 0, TimeSpan.Zero);
    static readonly DateTimeOffset _startsAt = new(2027, 1, 10, 15, 0, 0, TimeSpan.Zero);
    static readonly DateTimeOffset _endsAt = _startsAt.AddHours(2);

    readonly FakeTimeProvider _time = new(_createdAt);
    readonly Guid _creator = Guid.CreateVersion7();
    IHost? _host;

    static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        var builder = Host.CreateApplicationBuilder(
            new HostApplicationBuilderSettings { EnvironmentName = Environments.Development });
        builder.Configuration[$"ConnectionStrings:{HostApplicationBuilderExtensions.DatabaseConnectionName}"] =
            postgres.ConnectionStringFor($"transitions_{Guid.CreateVersion7():N}");
        builder.Services.AddSingleton<TimeProvider>(_time);
        builder.AddEventsModule();
        builder.Services.AddSingleton<ICurrentUser>(new FakeCurrentUser(_creator));
        builder.Services.AddSingleton<IUserDirectory>(new FakeUserDirectory());

        _host = builder.Build();

        await _host.StartAsync(CancellationToken);
    }

    public async ValueTask DisposeAsync()
    {
        if (_host is not null)
        {
            await _host.StopAsync(CancellationToken.None);
            _host.Dispose();
        }
    }

    [Fact]
    public async Task PublishedEvent_ReachingStartAndEnd_StoredStatusFollowsTime()
    {
        // Given
        var id = await SavePublishedEventAsync();

        // When, Then
        await RunJobAtAsync(_startsAt.AddSeconds(-1));
        (await ReadStatusAsync(id)).ShouldBe(EventStatus.Published);

        await RunJobAtAsync(_startsAt);
        (await ReadStatusAsync(id)).ShouldBe(EventStatus.Ongoing);

        await RunJobAtAsync(_endsAt.AddSeconds(-1));
        (await ReadStatusAsync(id)).ShouldBe(EventStatus.Ongoing);

        await RunJobAtAsync(_endsAt);
        (await ReadStatusAsync(id)).ShouldBe(EventStatus.Completed);
    }

    [Fact]
    public async Task OpenRegistrationWithPendingApplication_ReachingStart_IsClosedAndApplicationRejected()
    {
        // Given
        var id = await SaveEventAsync(item =>
        {
            item.Publish(_creator, _createdAt).IsError.ShouldBeFalse();
            item.OpenRegistration(_creator, _createdAt).IsError.ShouldBeFalse();
            item.SubmitRegistration(Guid.CreateVersion7(), _createdAt).IsError.ShouldBeFalse();
        });

        // When
        await RunJobAtAsync(_startsAt);

        // Then
        var found = await InContextAsync(context => context.Events
            .WithParts()
            .SingleAsync(item => item.Id == id, CancellationToken));
        found.RegistrationStatus.ShouldBe(EventRegistrationStatus.Closed);
        var registration = found.Registrations.ShouldHaveSingleItem();
        registration.Status.ShouldBe(RegistrationStatus.Rejected);
        registration.RejectionReason.ShouldBe(RejectionReason.EventStarted);
        registration.ResolvedAt.ShouldBe(_startsAt);
    }

    // The application was down for the whole event.
    [Fact]
    public async Task PublishedEventThatIsOver_RunningJob_IsCompletedAtOnce()
    {
        // Given
        var id = await SavePublishedEventAsync();

        // When
        await RunJobAtAsync(_endsAt);

        // Then
        (await ReadStatusAsync(id)).ShouldBe(EventStatus.Completed);
    }

    [Fact]
    public async Task DraftAndCancelledEvent_RunningJobAfterEnd_StatusesStay()
    {
        // Given
        var draft = await SaveEventAsync(_ => { });
        var cancelled = await SaveEventAsync(item =>
        {
            item.Publish(_creator, _createdAt).IsError.ShouldBeFalse();
            item.Cancel(_creator, _createdAt).IsError.ShouldBeFalse();
        });

        // When
        await RunJobAtAsync(_endsAt);

        // Then
        (await ReadStatusAsync(draft)).ShouldBe(EventStatus.Draft);
        (await ReadStatusAsync(cancelled)).ShouldBe(EventStatus.Cancelled);
    }

    [Fact]
    public async Task EventThatCannotBeSaved_RunningJob_OtherEventsStillStart()
    {
        // Given
        var before = await SavePublishedEventAsync();
        var broken = await SavePublishedEventAsync("Broken");
        var after = await SavePublishedEventAsync();
        await InContextAsync(context => context.Database.ExecuteSqlAsync(
            $"ALTER TABLE events.events ADD CONSTRAINT broken CHECK (name <> 'Broken' OR status = 'Published')",
            CancellationToken));

        // When
        await RunJobAtAsync(_startsAt);

        // Then
        (await ReadStatusAsync(before)).ShouldBe(EventStatus.Ongoing);
        (await ReadStatusAsync(broken)).ShouldBe(EventStatus.Published);
        (await ReadStatusAsync(after)).ShouldBe(EventStatus.Ongoing);
    }

    // Moving the clock also wakes the timer of the hosted job, so two runs may overlap. That is harmless: whichever
    // saves first wins, and the event is up to date when this run ends.
    Task RunJobAtAsync(DateTimeOffset now)
    {
        _time.SetUtcNow(now);

        return _host!.Services.GetServices<IHostedService>()
            .OfType<EventTransitionsJob>()
            .Single()
            .RunOnceAsync(CancellationToken);
    }

    Task<Guid> SavePublishedEventAsync(string name = "Hike") =>
        SaveEventAsync(item => item.Publish(_creator, _createdAt).IsError.ShouldBeFalse(), name);

    async Task<Guid> SaveEventAsync(Action<Event> prepare, string name = "Hike")
    {
        var item = Event.Create(
            _creator,
            name,
            "",
            Schedule.Create(_startsAt.DateTime, _endsAt.DateTime, "UTC").Value,
            EventPrivacy.Public,
            EventRegistrationPolicy.Manual,
            _createdAt);
        prepare(item);

        await InContextAsync(context =>
        {
            context.Events.Add(item);

            return context.SaveChangesAsync(CancellationToken);
        });

        return item.Id;
    }

    Task<EventStatus> ReadStatusAsync(Guid id) =>
        InContextAsync(context => context.Events
            .Where(item => item.Id == id)
            .Select(item => item.Status)
            .SingleAsync(CancellationToken));

    async Task<T> InContextAsync<T>(Func<EventsDbContext, Task<T>> action)
    {
        await using var scope = _host!.Services.CreateAsyncScope();

        return await action(scope.ServiceProvider.GetRequiredService<EventsDbContext>());
    }

    sealed record FakeCurrentUser(Guid Id) : ICurrentUser;
}
