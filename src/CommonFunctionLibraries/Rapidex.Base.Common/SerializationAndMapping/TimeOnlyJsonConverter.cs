using System;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Rapidex.SerializationAndMapping;

public class TimeOnlyJsonConverter : JsonConverter<TimeOnly>
{
    public override TimeOnly Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType != JsonTokenType.String)
            throw new JsonException($"Unexpected token parsing TimeOnly: {reader.TokenType}");

        string value = reader.GetString();
        if (TimeOnly.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.None, out TimeOnly timeOnly))
            return timeOnly;

        throw new JsonException($"Invalid time format: {value}");
    }

    public override void Write(Utf8JsonWriter writer, TimeOnly value, JsonSerializerOptions options)
    {
        writer.WriteStringValue(value.ToString("HH:mm:ss.fffffff", CultureInfo.InvariantCulture));
    }
}
