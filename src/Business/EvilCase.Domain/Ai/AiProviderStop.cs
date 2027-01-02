using System.Text.Json.Serialization;
using EvilBrains.EvilCase.Domain.Json;

namespace EvilBrains.EvilCase.Domain.Ai;

/// <summary>
/// Why the provider answers no call until somebody acts there or in the settings.
/// </summary>
[JsonConverter(typeof(StrictJsonStringEnumConverter<AiProviderStop>))]
public enum AiProviderStop
{
    KeyRejected = 0,

    /// <summary>
    /// The account at the provider spent its limit or its credit.
    /// </summary>
    SpendLimitReached = 1,
}
