using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Schuelerfirma.Api.Contracts.Events;

/// <summary>
/// Writes and reads a time of day as <c>"HH:mm"</c> (e.g. <c>"18:00"</c>), the format of the frontend type
/// <c>Event</c>. Without it, <see cref="TimeOnly"/> would be written as <c>"18:00:00"</c>. Only for the event
/// requests and responses; applied per property, so nothing else changes.
/// </summary>
/// <remarks>
/// Reading accepts exactly two-digit hours and minutes; seconds or any other format are rejected with a German
/// message, which ASP.NET Core returns as <c>400</c> at the field.
/// </remarks>
public sealed class HourMinuteJsonConverter : JsonConverter<TimeOnly>
{
    /// <summary>The format on the wire.</summary>
    public const string Format = "HH:mm";

    /// <summary>Message for a value in another format.</summary>
    public const string InvalidFormatMessage = "Bitte eine Uhrzeit im Format HH:mm angeben, z. B. 18:00.";

    /// <inheritdoc />
    public override TimeOnly Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.String
            && TimeOnly.TryParseExact(reader.GetString(), Format, CultureInfo.InvariantCulture, DateTimeStyles.None, out var time))
        {
            return time;
        }

        throw new JsonException(InvalidFormatMessage);
    }

    /// <inheritdoc />
    public override void Write(Utf8JsonWriter writer, TimeOnly value, JsonSerializerOptions options)
    {
        ArgumentNullException.ThrowIfNull(writer);
        writer.WriteStringValue(value.ToString(Format, CultureInfo.InvariantCulture));
    }
}
