using System.Text.Json;
using System.Text.Json.Serialization;

namespace DoenaSoft.NugetUpdater.Infrastructure;

/// <summary>
/// Tolerates JSON number tokens that some NuGet feed implementations emit as
/// floating-point (e.g. 42.0) where an integer property is expected, as well as
/// numbers encoded as JSON strings (e.g. "42").
/// </summary>
internal sealed class LenientInt32Converter : JsonConverter<int>
{
    public override int Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.Number)
        {
            if (reader.TryGetInt32(out var intValue))
            {
                return intValue;
            }

            if (reader.TryGetDouble(out var doubleValue))
            {
                return checked((int)doubleValue);
            }
        }

        if (reader.TokenType == JsonTokenType.String)
        {
            var raw = reader.GetString();
            if (int.TryParse(raw, out var parsed))
            {
                return parsed;
            }

            if (double.TryParse(raw, System.Globalization.NumberStyles.Any,
                    System.Globalization.CultureInfo.InvariantCulture, out var parsedDouble))
            {
                return checked((int)parsedDouble);
            }
        }

        throw new JsonException(
            $"Cannot convert JSON token '{reader.TokenType}' to Int32 at path.");
    }

    public override void Write(Utf8JsonWriter writer, int value, JsonSerializerOptions options)
        => writer.WriteNumberValue(value);
}
