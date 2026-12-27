using System.Text.Json;
using System.Text.Json.Serialization;
using EvilBrains.EvilCase.Domain.Enums;

namespace EvilBrains.EvilCase.Domain.Json;

/// <summary>
/// An enum in JSON is one member name. <c>JsonStringEnumConverter</c> also takes a list of names, so it is not the base.
/// </summary>
public sealed class StrictJsonStringEnumConverter<T> : JsonConverter<T>
    where T : struct, Enum
{
    public override T Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        var text = reader.TokenType == JsonTokenType.String ? reader.GetString() : null;

        return EnumName.ParseOrDefault<T>(text) ?? throw new JsonException();
    }

    public override T ReadAsPropertyName(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        return EnumName.ParseOrDefault<T>(reader.GetString()) ?? throw new JsonException();
    }

    public override void Write(Utf8JsonWriter writer, T value, JsonSerializerOptions options)
    {
        writer.WriteStringValue(Name(value));
    }

    public override void WriteAsPropertyName(Utf8JsonWriter writer, T value, JsonSerializerOptions options)
    {
        writer.WritePropertyName(Name(value));
    }

    private static string Name(T value)
    {
        return Enum.GetName(value) ?? throw new JsonException($"{value} is not a member of {typeof(T).Name}.");
    }
}
