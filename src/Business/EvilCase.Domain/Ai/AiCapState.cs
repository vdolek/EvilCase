using System.Text.Json.Serialization;
using EvilBrains.EvilCase.Domain.Json;

namespace EvilBrains.EvilCase.Domain.Ai;

[JsonConverter(typeof(StrictJsonStringEnumConverter<AiCapState>))]
public enum AiCapState
{
    Free = 0,

    /// <summary>
    /// At least 80 % is spent.
    /// </summary>
    Warning = 1,

    /// <summary>
    /// No further call is made.
    /// </summary>
    Reached = 2,
}
