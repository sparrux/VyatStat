using System.Text.Json;
using Microsoft.AspNetCore.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace VyatStat.UnitTests.Kernel.Api;

// Uses the JSON options of the host after AddKernelApi, the ones Minimal API writes responses with.
public sealed class UtcDateTimeOffsetJsonConverterTests : IDisposable
{
    readonly ApiTestHost _host = new();

    public void Dispose() => _host.Dispose();

    JsonSerializerOptions Options => _host.Services.GetRequiredService<IOptions<JsonOptions>>().Value.SerializerOptions;

    [Fact]
    public void MomentWithOffset_Writing_WritesUtcWithZ()
    {
        var moment = new DateTimeOffset(2027, 1, 10, 18, 0, 0, TimeSpan.FromHours(3));

        var json = JsonSerializer.Serialize(new Moment(moment, null), Options);

        json.ShouldBe("""{"at":"2027-01-10T15:00:00Z","missing":null}""");
    }

    [Fact]
    public void MomentWithFraction_Writing_KeepsFraction()
    {
        var moment = new DateTimeOffset(2027, 1, 10, 15, 0, 0, 250, TimeSpan.Zero);

        var json = JsonSerializer.Serialize(new Moment(moment, moment), Options);

        json.ShouldBe("""{"at":"2027-01-10T15:00:00.25Z","missing":"2027-01-10T15:00:00.25Z"}""");
    }

    [Fact]
    public void MomentWithOffset_Reading_KeepsInstant()
    {
        var moment = JsonSerializer.Deserialize<Moment>("""{"at":"2027-01-10T18:00:00+03:00"}""", Options);

        moment.ShouldNotBeNull();
        moment.At.ShouldBe(new DateTimeOffset(2027, 1, 10, 15, 0, 0, TimeSpan.Zero));
        moment.Missing.ShouldBeNull();
    }

    sealed record Moment(DateTimeOffset At, DateTimeOffset? Missing);
}
