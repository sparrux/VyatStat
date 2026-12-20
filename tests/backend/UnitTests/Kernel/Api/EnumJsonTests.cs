using System.Text.Json;
using Microsoft.AspNetCore.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace VyatStat.UnitTests.Kernel.Api;

// Uses the JSON options of the host after AddKernelApi, the ones Minimal API reads and writes bodies with.
public sealed class EnumJsonTests : IDisposable
{
    readonly ApiTestHost _host = new();

    public void Dispose() => _host.Dispose();

    JsonSerializerOptions Options => _host.Services.GetRequiredService<IOptions<JsonOptions>>().Value.SerializerOptions;

    [Fact]
    public void EnumValue_Writing_WritesCamelCaseString()
    {
        var json = JsonSerializer.Serialize(new Item(Stage.InProgress, 3), Options);

        json.ShouldBe("""{"stage":"inProgress","count":3}""");
    }

    [Fact]
    public void CamelCaseString_Reading_ReadsEnumValue()
    {
        var item = JsonSerializer.Deserialize<Item>("""{"stage":"inProgress","count":3}""", Options);

        item.ShouldBe(new Item(Stage.InProgress, 3));
    }

    [Fact]
    public void NumericEnumValue_Reading_Throws()
    {
        Should.Throw<JsonException>(() => JsonSerializer.Deserialize<Item>("""{"stage":1,"count":3}""", Options));
    }

    [Fact]
    public void NumberInString_Reading_Throws()
    {
        Should.Throw<JsonException>(
            () => JsonSerializer.Deserialize<Item>("""{"stage":"draft","count":"3"}""", Options));
    }

    sealed record Item(Stage Stage, int Count);

    enum Stage
    {
        Draft,
        InProgress,
    }
}
