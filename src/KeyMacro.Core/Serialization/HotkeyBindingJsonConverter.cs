using System.Text.Json;
using System.Text.Json.Serialization;
using KeyMacro.Core.Models;

namespace KeyMacro.Core.Serialization;

public sealed class HotkeyBindingJsonConverter : JsonConverter<HotkeyBinding>
{
    public override HotkeyBinding Read(
        ref Utf8JsonReader reader,
        Type typeToConvert,
        JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.Null)
        {
            return HotkeyBinding.None;
        }

        if (reader.TokenType != JsonTokenType.String)
        {
            throw new JsonException("A hotkey must be a string.");
        }

        var text = reader.GetString();
        if (string.IsNullOrWhiteSpace(text))
        {
            return HotkeyBinding.None;
        }

        if (!HotkeyBinding.TryParse(text, out var binding))
        {
            throw new JsonException($"Invalid hotkey: {text}");
        }

        return binding;
    }

    public override void Write(
        Utf8JsonWriter writer,
        HotkeyBinding value,
        JsonSerializerOptions options)
    {
        writer.WriteStringValue(value.IsEmpty ? string.Empty : value.ToString());
    }
}
