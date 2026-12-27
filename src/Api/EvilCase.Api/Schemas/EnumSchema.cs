using System.Text.Json.Nodes;

namespace EvilBrains.EvilCase.Api.Schemas;

/// <summary>
/// The schema generators list no names for an enum behind a converter of our own.
/// </summary>
internal static class EnumSchema
{
    /// <summary>
    /// The names a schema of the type or of its nullable allows, or null for a type that is no enum.
    /// </summary>
    public static List<JsonNode>? NamesOrDefault(Type type)
    {
        var enumType = Nullable.GetUnderlyingType(type) ?? type;

        return enumType.IsEnum ? [.. Enum.GetNames(enumType).Select(static name => (JsonNode)name)] : null;
    }
}
