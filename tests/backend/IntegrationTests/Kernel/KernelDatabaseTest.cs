using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Time.Testing;
using VyatStat.IntegrationTests.Kernel.TestModel;
using VyatStat.Kernel.Application;
using VyatStat.Kernel.Infrastructure;

namespace VyatStat.IntegrationTests.Kernel;

// Starts a host the way a module does: AddHandlers for the domain event handlers, AddModuleDbContext for the
// database. Starting it applies the test migration.
public abstract class KernelDatabaseTest(PostgresFixture postgres) : IAsyncLifetime
{
    IHost? _host;

    protected FakeTimeProvider Time { get; } = new(new DateTimeOffset(2027, 1, 10, 15, 0, 0, TimeSpan.Zero));

    protected static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        var builder = Host.CreateApplicationBuilder();
        builder.Configuration[$"ConnectionStrings:{HostApplicationBuilderExtensions.DatabaseConnectionName}"] =
            postgres.ConnectionString;
        builder.Services.AddSingleton<TimeProvider>(Time);
        builder.Services.AddHandlers(typeof(KernelDatabaseTest).Assembly);
        builder.AddModuleDbContext<TestDbContext>();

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

        GC.SuppressFinalize(this);
    }

    // Each call is a new scope and a new DbContext, like one request.
    internal async Task<T> InScopeAsync<T>(Func<TestDbContext, Task<T>> action)
    {
        await using var scope = _host!.Services.CreateAsyncScope();

        return await action(scope.ServiceProvider.GetRequiredService<TestDbContext>());
    }

    internal Task InScopeAsync(Func<TestDbContext, Task> action) =>
        InScopeAsync(async context =>
        {
            await action(context);

            return true;
        });

    internal async Task<Note> SaveNewNoteAsync(string title = "Note")
    {
        var note = new Note(title, new NoteDetails("green"));

        await InScopeAsync(async context =>
        {
            context.Notes.Add(note);
            await context.SaveChangesAsync(CancellationToken);
        });

        return note;
    }
}
