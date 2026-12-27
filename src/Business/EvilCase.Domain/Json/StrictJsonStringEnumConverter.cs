using System.Text.Json.Serialization;

namespace EvilBrains.EvilCase.Domain.Json;

/// <summary>
/// The framework's converter with numbers refused; an attribute cannot pass the option.
/// </summary>
public sealed class StrictJsonStringEnumConverter<T> : JsonStringEnumConverter<T>
    where T : struct, Enum
{
    public StrictJsonStringEnumConverter()
        : base(namingPolicy: null, allowIntegerValues: false)
    { }
}
