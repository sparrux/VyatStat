using System.Text.Json;
using System.Text.Json.Serialization;

namespace VyatStat.Kernel.Api.Json;

// API conventions: moments are ISO 8601 in UTC with the Z suffix ("2027-01-10T15:00:00Z"). The default converter
// writes the offset as "+00:00", so the value is written as a UTC DateTime, which System.Text.Json formats with Z.
// Reading accepts any ISO 8601 offset and keeps it; the domain converts to UTC where it needs to.
sealed class UtcDateTimeOffsetJsonConverter : JsonConverter<DateTimeOffset>
{
    public override DateTimeOffset Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
        reader.GetDateTimeOffset();

    public override void Write(Utf8JsonWriter writer, DateTimeOffset value, JsonSerializerOptions options) =>
        writer.WriteStringValue(value.UtcDateTime);
}
