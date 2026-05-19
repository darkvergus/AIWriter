using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace AIWriter.Application.CharaCards;

public sealed class CharaCardV2EntryPositionConverter : JsonConverter<string?>
{
    public override string? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.Null)
        {
            return "before_char";
        }

        if (reader.TokenType == JsonTokenType.String)
        {
            string? positionText = reader.GetString();

            if (string.IsNullOrWhiteSpace(positionText))
            {
                return "before_char";
            }

            return int.TryParse(positionText, NumberStyles.Integer, CultureInfo.InvariantCulture, out int numericPosition) ? ConvertNumericPosition(numericPosition) : positionText.Trim();
        }

        if (reader.TokenType == JsonTokenType.Number)
        {
            return reader.TryGetInt32(out int numericPosition) ? ConvertNumericPosition(numericPosition) : "before_char";
        }

        using JsonDocument skippedValue = JsonDocument.ParseValue(ref reader);

        return "before_char";
    }

    public override void Write(Utf8JsonWriter writer, string? value, JsonSerializerOptions options)
    {
        string normalizedPosition = NormalizePosition(value);
        writer.WriteStringValue(normalizedPosition);
    }

    private static string ConvertNumericPosition(int numericPosition) =>
        numericPosition switch
        {
            0 => "before_char",
            1 => "after_char",
            _ => "before_char"
        };

    private static string NormalizePosition(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return "before_char";
        }

        string trimmedValue = value.Trim();

        return int.TryParse(trimmedValue, NumberStyles.Integer, CultureInfo.InvariantCulture, out int numericPosition) ? ConvertNumericPosition(numericPosition) : trimmedValue;
    }
}