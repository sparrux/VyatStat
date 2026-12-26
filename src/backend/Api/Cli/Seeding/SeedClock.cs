namespace VyatStat.Api.Cli.Seeding;

/// <summary>The clock of the <c>seed</c> command: the system one that can be moved.</summary>
sealed class SeedClock : TimeProvider
{
    DateTimeOffset? _moment;

    public static DateTimeOffset RealNow => System.GetUtcNow();

    public override DateTimeOffset GetUtcNow() => _moment ?? RealNow;

    public void Set(DateTimeOffset moment) => _moment = moment;

    public void Advance(TimeSpan time) => _moment = GetUtcNow() + time;
}
