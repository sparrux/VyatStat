using ErrorOr;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Time.Testing;
using Npgsql;
using VyatStat.Events.Application;
using VyatStat.Events.Application.Features.Events;
using VyatStat.Events.Application.Features.Events.Queries.GetEvent;
using VyatStat.Events.Domain.Events;
using VyatStat.Events.Infrastructure;
using VyatStat.Events.Infrastructure.Persistence;
using VyatStat.Identity.Contracts;
using VyatStat.Kernel.Application;
using VyatStat.Kernel.Application.Pipeline.Commands;
using VyatStat.Kernel.Infrastructure;
using VyatStat.Kernel.Infrastructure.Persistence;

namespace VyatStat.IntegrationTests.Events;

// Starts a host with the Events module, which applies its migrations.
public sealed class EventPersistenceTests(PostgresFixture postgres) : IAsyncLifetime
{
    static readonly DateTimeOffset _now = new(2027, 1, 1, 12, 0, 0, TimeSpan.Zero);
    static readonly DateTime _localStart = new(2027, 1, 10, 18, 0, 0);

    readonly Guid _creator = Guid.CreateVersion7();
    IHost? _host;

    static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        // Development checks at startup that every service can be constructed, wherever the tests run.
        var builder = Host.CreateApplicationBuilder(
            new HostApplicationBuilderSettings { EnvironmentName = Environments.Development });
        builder.Configuration[$"ConnectionStrings:{HostApplicationBuilderExtensions.DatabaseConnectionName}"] =
            postgres.ConnectionString;
        // Before the events start: otherwise the transitions job would change them.
        builder.Services.AddSingleton<TimeProvider>(new FakeTimeProvider(_now));
        builder.AddEventsModule();
        // The handlers need the user; the real one comes from the HTTP request (Kernel.Api).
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
    public async Task StartedHost_ComparingModelWithMigrations_HasNoPendingChanges()
    {
        // Given
        await using var scope = _host!.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<EventsDbContext>();

        // When
        var pending = context.Database.HasPendingModelChanges();
        var notApplied = await context.Database.GetPendingMigrationsAsync(CancellationToken);

        // Then
        pending.ShouldBeFalse("The Events model changed without a migration: run dotnet ef migrations add.");
        notApplied.ShouldBeEmpty();
    }

    [Fact]
    public async Task NewEvent_SavingAndFinding_ComesBackWhole()
    {
        // Given
        var saved = await SaveNewEventAsync();

        // When
        var found = await FindAsync(saved.Id);

        // Then
        found.ShouldNotBeNull();
        found.Name.ShouldBe("Hike");
        found.Description.ShouldBe("Bring water");
        found.Schedule.ShouldBe(saved.Schedule);
        found.Status.ShouldBe(EventStatus.Draft);
        found.Privacy.ShouldBe(EventPrivacy.Private);
        found.RegistrationStatus.ShouldBe(EventRegistrationStatus.Closed);
        found.RegistrationPolicy.ShouldBe(EventRegistrationPolicy.Auto);
        found.CreatedAt.ShouldBe(_now);
        found.DeletedAt.ShouldBeNull();
        found.Roles.Select(role => (role.Id, role.Name, role.Kind, role.Permissions)).ShouldBe(
            saved.Roles.Select(role => (role.Id, role.Name, role.Kind, role.Permissions)),
            ignoreOrder: true);

        var actor = found.Actors.ShouldHaveSingleItem();
        actor.UserId.ShouldBe(_creator);
        actor.JoinedAt.ShouldBe(_now);
        actor.Roles.Select(assigned => assigned.Role.Kind).ShouldBe(
            [EventRoleKind.Creator, EventRoleKind.Organizer],
            ignoreOrder: true);
    }

    [Fact]
    public async Task FoundEvent_ChangingAndSaving_ChangesStored()
    {
        // Given
        var id = (await SaveNewEventAsync()).Id;
        var schedule = ScheduleFrom(_localStart.AddDays(1));

        // When
        await InScopeAsync(async context =>
        {
            var item = await context.Events.WithParts().SingleAsync(found => found.Id == id, CancellationToken);
            item.Publish(_creator, _now).IsError.ShouldBeFalse();
            item.Edit(_creator, "Run", "", schedule, EventPrivacy.Public, EventRegistrationPolicy.Manual, _now)
                .IsError.ShouldBeFalse();
            await context.Save(CancellationToken);
        });

        // Then
        var found = await FindAsync(id);
        found.ShouldNotBeNull();
        found.Name.ShouldBe("Run");
        found.Description.ShouldBeEmpty();
        found.Schedule.ShouldBe(schedule);
        found.Status.ShouldBe(EventStatus.Published);
        found.Privacy.ShouldBe(EventPrivacy.Public);
        found.RegistrationPolicy.ShouldBe(EventRegistrationPolicy.Manual);
    }

    [Fact]
    public async Task DeletedEvent_Finding_NotFoundButRowKept()
    {
        // Given
        var id = (await SaveNewEventAsync()).Id;

        // When
        await InScopeAsync(async context =>
        {
            var item = await context.Events.WithParts().SingleAsync(found => found.Id == id, CancellationToken);
            item.Delete(_creator, _now).IsError.ShouldBeFalse();
            await context.Save(CancellationToken);
        });

        // Then
        (await FindAsync(id)).ShouldBeNull();
        var deletedAt = await InContextAsync(context => context.Events
            .IgnoreQueryFilters([QueryFilters.SoftDelete])
            .Where(item => item.Id == id)
            .Select(item => item.DeletedAt)
            .SingleAsync(CancellationToken));
        deletedAt.ShouldBe(_now);
    }

    [Fact]
    public async Task DeletedRole_Finding_HiddenFromEventAndItsMember()
    {
        // Given
        var id = (await SaveNewEventAsync()).Id;
        await ExecuteAsync($"UPDATE events.event_roles SET deleted_at = now() WHERE event_id = {id} AND kind = 'Organizer'");

        // When
        var found = await FindAsync(id);

        // Then
        found.ShouldNotBeNull();
        found.Roles.Select(role => role.Kind).ShouldBe(
            [EventRoleKind.Creator, EventRoleKind.Participant],
            ignoreOrder: true);
        found.Actors.Single().Roles.Single().Role.Kind.ShouldBe(EventRoleKind.Creator);
    }

    [Fact]
    public async Task EventChangedAfterLoading_Saving_ReturnsConflictAndKeepsFirstChange()
    {
        // Given
        var id = (await SaveNewEventAsync()).Id;

        await InScopeAsync(async context =>
        {
            var item = await context.Events.WithParts().SingleAsync(found => found.Id == id, CancellationToken);
            await InScopeAsync(async others =>
            {
                var same = await others.Events.WithParts().SingleAsync(found => found.Id == id, CancellationToken);
                same.Publish(_creator, _now).IsError.ShouldBeFalse();
                await others.Save(CancellationToken);
            });
            item.Edit(
                _creator, "Late", "", item.Schedule, item.Privacy, item.RegistrationPolicy, _now)
                .IsError.ShouldBeFalse();

            // When
            var result = await context.Save(CancellationToken);
            result.FirstError.Code.ShouldBe("Common.ConcurrentChange");
            result.FirstError.Type.ShouldBe(ErrorType.Conflict);
        });

        // Then
        var found = await FindAsync(id);
        found.ShouldNotBeNull();
        found.Name.ShouldBe("Hike");
        found.Status.ShouldBe(EventStatus.Published);
    }

    // An application alone does not change the events row, but the aggregate must still notice the change (ADR-026).
    [Fact]
    public async Task EventStartedAfterLoading_SavingApplication_ReturnsConflictAndNothingStored()
    {
        // Given
        var id = await SaveOpenEventAsync();
        var startsAt = ScheduleFrom(_localStart).StartsAt;

        await InScopeAsync(async context =>
        {
            var item = await context.Events.WithParts().SingleAsync(found => found.Id == id, CancellationToken);
            await InScopeAsync(async others =>
            {
                var same = await others.Events.WithParts().SingleAsync(found => found.Id == id, CancellationToken);
                same.Start(startsAt);
                (await others.Save(CancellationToken)).IsError.ShouldBeFalse();
            });
            item.SubmitRegistration(Guid.CreateVersion7(), _now).IsError.ShouldBeFalse();

            // When
            var result = await context.Save(CancellationToken);
            result.FirstError.Code.ShouldBe("Common.ConcurrentChange");
        });

        // Then
        var found = await FindAsync(id);
        found.ShouldNotBeNull();
        found.Status.ShouldBe(EventStatus.Ongoing);
        found.Registrations.ShouldBeEmpty();
    }

    [Theory]
    [InlineData(EventRegistrationPolicy.Manual)]
    [InlineData(EventRegistrationPolicy.Auto)]
    public async Task SameUserApplyingTwiceAtOnce_Saving_SecondReturnsConflict(EventRegistrationPolicy policy)
    {
        // Given
        var id = await SaveOpenEventAsync(policy);
        var user = Guid.CreateVersion7();

        await InScopeAsync(async context =>
        {
            var item = await context.Events.WithParts().SingleAsync(found => found.Id == id, CancellationToken);
            await InScopeAsync(async others =>
            {
                var same = await others.Events.WithParts().SingleAsync(found => found.Id == id, CancellationToken);
                same.SubmitRegistration(user, _now).IsError.ShouldBeFalse();
                (await others.Save(CancellationToken)).IsError.ShouldBeFalse();
            });
            item.SubmitRegistration(user, _now).IsError.ShouldBeFalse();

            // When
            var result = await context.Save(CancellationToken);
            result.FirstError.Code.ShouldBe("Common.ConcurrentChange");
        });

        // Then
        var found = await FindAsync(id);
        found.ShouldNotBeNull();
        found.Registrations.ShouldHaveSingleItem().UserId.ShouldBe(user);
    }

    [Fact]
    public async Task CurrentMember_AddingSecondMembership_ViolatesUniqueIndex()
    {
        // Given
        var id = (await SaveNewEventAsync()).Id;

        // When
        var exception = await Should.ThrowAsync<PostgresException>(() => InsertMembershipAsync(id));

        // Then
        exception.SqlState.ShouldBe(PostgresErrorCodes.UniqueViolation);
        exception.ConstraintName.ShouldBe("ix_event_actors_event_id_user_id");
    }

    [Fact]
    public async Task MemberWhoLeft_AddingAgain_OnlyNewMembershipFoundAndOldRowKept()
    {
        // Given
        var id = (await SaveNewEventAsync()).Id;
        var user = Guid.CreateVersion7();
        await ChangeAsync(id, item => item.AddActor(user, _creator, _now).IsError.ShouldBeFalse());
        await ChangeAsync(id, item => item.Leave(user, _now).IsError.ShouldBeFalse());
        (await FindAsync(id)).ShouldNotBeNull().Actors.ShouldHaveSingleItem().UserId.ShouldBe(_creator);

        // When
        await ChangeAsync(id, item => item.AddActor(user, _creator, _now).IsError.ShouldBeFalse());

        // Then
        var current = (await FindAsync(id)).ShouldNotBeNull().Actors.Single(actor => actor.UserId == user);
        current.Roles.ShouldHaveSingleItem().Role.Kind.ShouldBe(EventRoleKind.Participant);
        var rows = await InContextAsync(context => context.Set<EventActor>()
            .IgnoreQueryFilters([QueryFilters.SoftDelete])
            .Where(actor => actor.UserId == user)
            .Select(actor => actor.DeletedAt)
            .ToListAsync(CancellationToken));
        rows.ShouldBe([_now, null], ignoreOrder: true);
    }

    [Fact]
    public async Task RolesOfMember_ReplacingAndDeletingRole_StoredAndDeletedAssignmentKept()
    {
        // Given
        var id = (await SaveNewEventAsync()).Id;
        var user = Guid.CreateVersion7();
        await ChangeAsync(id, item => item.AddActor(user, _creator, _now).IsError.ShouldBeFalse());
        var permissions = new EventPermissions { CanPublish = true };

        // When: a new role replaces the only one, changes and is deleted.
        await ChangeAsync(id, item =>
        {
            var role = item.CreateRole("Cook", EventPermissions.None, _creator, _now).Value;
            var actor = item.Actors.Single(found => found.UserId == user);
            item.AssignRoles(actor.Id, [role.Id], _creator, _now).IsError.ShouldBeFalse();
        });
        await ChangeAsync(id, item => item
            .EditRole(CustomRole(item).Id, "Chef", permissions, _creator, _now).IsError.ShouldBeFalse());

        // Then
        var changed = (await FindAsync(id)).ShouldNotBeNull();
        var assigned = changed.Actors.Single(actor => actor.UserId == user).Roles.ShouldHaveSingleItem().Role;
        (assigned.Name, assigned.Kind, assigned.Permissions).ShouldBe(("Chef", EventRoleKind.Custom, permissions));

        await ChangeAsync(id, item => item.DeleteRole(CustomRole(item).Id, _creator, _now).IsError.ShouldBeFalse());
        var found = (await FindAsync(id)).ShouldNotBeNull();
        found.Roles.ShouldAllBe(role => role.Kind != EventRoleKind.Custom);
        var member = found.Actors.Single(actor => actor.UserId == user);
        member.Roles.ShouldHaveSingleItem().Role.Kind.ShouldBe(EventRoleKind.Participant);

        var rows = await InContextAsync(context => context.Set<EventActorRole>()
            .IgnoreQueryFilters([QueryFilters.SoftDelete])
            .Where(row => row.ActorId == member.Id)
            .Select(row => row.Role.Kind)
            .ToListAsync(CancellationToken));
        rows.ShouldBe([EventRoleKind.Custom, EventRoleKind.Participant], ignoreOrder: true);
    }

    // The unique name has no index: the version of the aggregate covers two requests at once (ADR-026).
    [Fact]
    public async Task SameRoleNameCreatedTwiceAtOnce_Saving_SecondReturnsConflict()
    {
        // Given
        var id = (await SaveNewEventAsync()).Id;

        await InScopeAsync(async context =>
        {
            var item = await context.Events.WithParts().SingleAsync(found => found.Id == id, CancellationToken);
            await ChangeAsync(id, same => Create(same));
            Create(item);

            // When
            var result = await context.Save(CancellationToken);
            result.FirstError.Code.ShouldBe("Common.ConcurrentChange");
        });

        // Then
        (await FindAsync(id)).ShouldNotBeNull().Roles.Count(role => role.Name == "Cook").ShouldBe(1);

        void Create(Event item) =>
            item.CreateRole("Cook", EventPermissions.None, _creator, _now).IsError.ShouldBeFalse();
    }

    // Two organizers add the same user, or one adds a user who is being approved at the same moment.
    [Fact]
    public async Task SameUserAddedTwiceAtOnce_Saving_SecondReturnsConflict()
    {
        // Given
        var id = (await SaveNewEventAsync()).Id;
        var user = Guid.CreateVersion7();

        await InScopeAsync(async context =>
        {
            var item = await context.Events.WithParts().SingleAsync(found => found.Id == id, CancellationToken);
            await ChangeAsync(id, same => same.AddActor(user, _creator, _now).IsError.ShouldBeFalse());
            item.AddActor(user, _creator, _now).IsError.ShouldBeFalse();

            // When
            var result = await context.Save(CancellationToken);
            result.FirstError.Code.ShouldBe("Common.ConcurrentChange");
        });

        // Then
        (await FindAsync(id)).ShouldNotBeNull().Actors.Count(actor => actor.UserId == user).ShouldBe(1);
    }

    [Fact]
    public async Task FormerMember_ReadingPrivateEvent_NotFound()
    {
        // Given
        var id = (await SaveNewEventAsync()).Id;
        (await ReadDetailsAsync(id)).IsError.ShouldBeFalse();
        await ExecuteAsync($"UPDATE events.event_actors SET deleted_at = now() WHERE event_id = {id}");

        // When
        var details = await ReadDetailsAsync(id);

        // Then
        details.FirstError.ShouldBe(EventErrors.NotFound);
    }

    [Fact]
    public async Task NewEvent_ReadingRow_EnumsStoredAsNames()
    {
        // Given
        var id = (await SaveNewEventAsync()).Id;

        // When
        var values = await InContextAsync(context => context.Database
            .SqlQuery<string>($"""
                SELECT concat_ws(' ', status, privacy, registration_status, registration_policy) AS "Value"
                FROM events.events WHERE id = {id}
                """)
            .SingleAsync(CancellationToken));

        // Then
        values.ShouldBe("Draft Private Closed Auto");
    }

    // The index serves the search only if its operator class fits ILIKE. A small table is read in other
    // ways, so they are turned off; the settings are gone when the connection returns to the pool.
    [Fact]
    public async Task SearchByPartOfName_Explaining_UsesTrigramIndex()
    {
        // When
        var plan = await InContextAsync(async context =>
        {
            await context.Database.OpenConnectionAsync(CancellationToken);
            await context.Database.ExecuteSqlAsync(
                $"SET enable_seqscan = off; SET enable_indexscan = off; SET enable_indexonlyscan = off",
                CancellationToken);

            return await context.Database
                .SqlQuery<string>($"EXPLAIN SELECT id FROM events.events WHERE name ILIKE '%hike%'")
                .ToListAsync(CancellationToken);
        });

        // Then
        plan.ShouldContain(line => line.Contains("ix_events_name", StringComparison.Ordinal));
    }

    static EventRole CustomRole(Event item) => item.Roles.Single(role => role.Kind == EventRoleKind.Custom);

    static Schedule ScheduleFrom(DateTime localStart) =>
        Schedule.Create(localStart, localStart.AddHours(2), "Europe/Moscow").Value;

    async Task<Event> SaveNewEventAsync()
    {
        var item = Event.Create(
            _creator,
            "Hike",
            "Bring water",
            ScheduleFrom(_localStart),
            EventPrivacy.Private,
            EventRegistrationPolicy.Auto,
            _now);

        await InScopeAsync(async context =>
        {
            context.Events.Add(item);
            await context.Save(CancellationToken);
        });

        return item;
    }

    async Task<Guid> SaveOpenEventAsync(EventRegistrationPolicy policy = EventRegistrationPolicy.Manual)
    {
        var item = Event.Create(
            _creator, "Hike", "", ScheduleFrom(_localStart), EventPrivacy.Public, policy, _now);
        item.Publish(_creator, _now).IsError.ShouldBeFalse();
        item.OpenRegistration(_creator, _now).IsError.ShouldBeFalse();

        await InScopeAsync(async context =>
        {
            context.Events.Add(item);
            (await context.Save(CancellationToken)).IsError.ShouldBeFalse();
        });

        return item.Id;
    }

    async Task<Event?> FindAsync(Guid id)
    {
        await using var scope = _host!.Services.CreateAsyncScope();

        return await scope.ServiceProvider.GetRequiredService<IEventsDbContext>().Events
            .WithParts()
            .SingleOrDefaultAsync(item => item.Id == id, CancellationToken);
    }

    async Task<ErrorOr<EventDetails>> ReadDetailsAsync(Guid id)
    {
        await using var scope = _host!.Services.CreateAsyncScope();

        return await scope.ServiceProvider.GetRequiredService<ICommandHandler<GetEventQuery, EventDetails>>()
            .Handle(new GetEventQuery(id), CancellationToken);
    }

    // Around the domain, which refuses a second membership itself.
    async Task<Guid> InsertMembershipAsync(Guid eventId)
    {
        var id = Guid.CreateVersion7();
        await ExecuteAsync($"""
            INSERT INTO events.event_actors (id, event_id, user_id, joined_at)
            VALUES ({id}, {eventId}, {_creator}, now())
            """);

        return id;
    }

    Task<int> ExecuteAsync(FormattableString sql) =>
        InContextAsync(context => context.Database.ExecuteSqlInterpolatedAsync(sql, CancellationToken));

    Task ChangeAsync(Guid id, Action<Event> change) => InScopeAsync(async context =>
    {
        change(await context.Events.WithParts().SingleAsync(found => found.Id == id, CancellationToken));
        (await context.Save(CancellationToken)).IsError.ShouldBeFalse();
    });

    // Each call is a new scope and a new DbContext, like one request.
    async Task InScopeAsync(Func<IEventsDbContext, Task> action)
    {
        await using var scope = _host!.Services.CreateAsyncScope();

        await action(scope.ServiceProvider.GetRequiredService<IEventsDbContext>());
    }

    async Task<T> InContextAsync<T>(Func<EventsDbContext, Task<T>> action)
    {
        await using var scope = _host!.Services.CreateAsyncScope();

        return await action(scope.ServiceProvider.GetRequiredService<EventsDbContext>());
    }

    sealed record FakeCurrentUser(Guid Id) : ICurrentUser;
}
