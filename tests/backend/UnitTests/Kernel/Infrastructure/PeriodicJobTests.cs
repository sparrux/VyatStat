using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;
using Microsoft.Extensions.Time.Testing;
using VyatStat.Kernel.Infrastructure.BackgroundJobs;

namespace VyatStat.UnitTests.Kernel.Infrastructure;

public sealed class PeriodicJobTests
{
    static readonly TimeSpan _wait = TimeSpan.FromSeconds(5);

    readonly FakeTimeProvider _time = new();
    readonly FakeLogger<CountingJob> _logger = new();

    [Fact]
    public async Task StartedJob_Starting_RunsOnceRightAway()
    {
        using var job = CreateJob();

        await job.StartAsync(CancellationToken);

        (await job.Runs.WaitAsync(_wait, CancellationToken)).ShouldBeTrue();
        await job.StopAsync(CancellationToken);
    }

    [Fact]
    public async Task IntervalPassed_Ticking_RunsAgain()
    {
        using var job = CreateJob();
        await job.StartAsync(CancellationToken);
        await job.Runs.WaitAsync(_wait, CancellationToken);

        _time.Advance(CountingJob.EveryMinute);

        (await job.Runs.WaitAsync(_wait, CancellationToken)).ShouldBeTrue();
        await job.StopAsync(CancellationToken);
    }

    [Fact]
    public async Task ThrowingRun_Running_ErrorLoggedAndJobKeepsRunning()
    {
        using var job = CreateJob(throwOnFirstRun: true);
        await job.StartAsync(CancellationToken);
        await job.Runs.WaitAsync(_wait, CancellationToken);

        _time.Advance(CountingJob.EveryMinute);

        (await job.Runs.WaitAsync(_wait, CancellationToken)).ShouldBeTrue();
        _logger.Collector.GetSnapshot().ShouldContain(record =>
            record.Level == LogLevel.Error && record.Exception is InvalidOperationException);
        await job.StopAsync(CancellationToken);
    }

    [Fact]
    public async Task ScopedService_Running_EachRunGetsOwnScope()
    {
        using var job = CreateJob();
        await job.StartAsync(CancellationToken);
        await job.Runs.WaitAsync(_wait, CancellationToken);

        _time.Advance(CountingJob.EveryMinute);
        await job.Runs.WaitAsync(_wait, CancellationToken);

        job.Scopes.Distinct().Count().ShouldBe(2);
        await job.StopAsync(CancellationToken);
    }

    static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    CountingJob CreateJob(bool throwOnFirstRun = false)
    {
        var services = new ServiceCollection()
            .AddScoped<ScopeMarker>()
            .BuildServiceProvider();

        return new CountingJob(services.GetRequiredService<IServiceScopeFactory>(), _time, _logger, throwOnFirstRun);
    }

    sealed class ScopeMarker;

    sealed class CountingJob(
        IServiceScopeFactory scopeFactory,
        TimeProvider timeProvider,
        ILogger<CountingJob> logger,
        bool throwOnFirstRun) : PeriodicJob(scopeFactory, timeProvider, logger)
    {
        public static readonly TimeSpan EveryMinute = TimeSpan.FromMinutes(1);

        int _count;

        public SemaphoreSlim Runs { get; } = new(0);

        public List<object> Scopes { get; } = [];

        protected override TimeSpan Interval => EveryMinute;

        protected override Task RunAsync(IServiceProvider services, CancellationToken cancellationToken)
        {
            Scopes.Add(services.GetRequiredService<ScopeMarker>());
            Runs.Release();

            if (++_count == 1 && throwOnFirstRun)
            {
                throw new InvalidOperationException("First run failed.");
            }

            return Task.CompletedTask;
        }

        public override void Dispose()
        {
            Runs.Dispose();
            base.Dispose();
        }
    }
}
