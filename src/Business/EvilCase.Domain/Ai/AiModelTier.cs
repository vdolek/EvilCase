using System.Text.Json.Serialization;
using EvilBrains.EvilCase.Domain.Json;

namespace EvilBrains.EvilCase.Domain.Ai;

/// <summary>
/// Which of the two models the tenant chose a feature works with.
/// </summary>
[JsonConverter(typeof(StrictJsonStringEnumConverter<AiModelTier>))]
public enum AiModelTier
{
    Fast = 0,

    Strong = 1,
}
