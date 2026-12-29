using System.Text.Json.Serialization;
using EvilBrains.EvilCase.Domain.Json;

namespace EvilBrains.EvilCase.Domain.Ai;

[JsonConverter(typeof(StrictJsonStringEnumConverter<AiProvider>))]
public enum AiProvider
{
    Anthropic = 0,
}
