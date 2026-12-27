namespace EvilBrains.EvilCase.Domain.Enums;

/// <summary>
/// Reads an enum from text by one exact member name, letter case included; <c>Enum.Parse</c> also takes a number and a list of names.
/// </summary>
public static class EnumName
{
    public static T Parse<T>(string? text)
        where T : struct, Enum
    {
        return ParseOrDefault<T>(text) ?? throw new FormatException($"'{text}' is not a member of {typeof(T).Name}.");
    }

    public static T? ParseOrDefault<T>(string? text)
        where T : struct, Enum
    {
        var name = Array.Find(Enum.GetNames<T>(), name => string.Equals(name, text, StringComparison.Ordinal));

        return name is null ? null : Enum.Parse<T>(name);
    }
}
