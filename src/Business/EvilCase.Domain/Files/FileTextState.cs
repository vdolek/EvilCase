using System.Text.Json.Serialization;
using EvilBrains.EvilCase.Domain.Json;

namespace EvilBrains.EvilCase.Domain.Files;

/// <summary>
/// Where the stored text of a file version stands.
/// </summary>
[JsonConverter(typeof(StrictJsonStringEnumConverter<FileTextState>))]
public enum FileTextState
{
    /// <summary>
    /// Waits in the queue, runs, or waits for another attempt.
    /// </summary>
    Pending = 0,

    Done = 1,

    /// <summary>
    /// The format carries no text, or the document is empty.
    /// </summary>
    NoText = 2,

    /// <summary>
    /// The text was not made and nothing makes it by itself.
    /// </summary>
    NotTranscribed = 3,

    Unreadable = 4,
}
