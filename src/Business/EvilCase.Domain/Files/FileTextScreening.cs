using System.Text.Json.Serialization;
using EvilBrains.EvilCase.Domain.Json;

namespace EvilBrains.EvilCase.Domain.Files;

/// <summary>
/// Where the check of a wording for instructions meant for an AI stands.
/// </summary>
[JsonConverter(typeof(StrictJsonStringEnumConverter<FileTextScreening>))]
public enum FileTextScreening
{
    /// <summary>
    /// Waits in the queue, runs, or waits for another attempt.
    /// </summary>
    Pending = 0,

    Clean = 1,

    Flagged = 2,

    /// <summary>
    /// Flagged, and a user took the flag away.
    /// </summary>
    FlagRemoved = 3,

    /// <summary>
    /// The check was asked for and never came to its end.
    /// </summary>
    NotScreened = 4,
}
