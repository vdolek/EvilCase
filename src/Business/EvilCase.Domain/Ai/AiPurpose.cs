using System.Text.Json.Serialization;
using EvilBrains.EvilCase.Domain.Json;

namespace EvilBrains.EvilCase.Domain.Ai;

/// <summary>
/// What a model is called for; the usage is broken down by it.
/// </summary>
[JsonConverter(typeof(StrictJsonStringEnumConverter<AiPurpose>))]
public enum AiPurpose
{
    FileTranscription = 0,
}
