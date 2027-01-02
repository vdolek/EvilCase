using System.Text.Json.Serialization;
using EvilBrains.EvilCase.Domain.Json;

namespace EvilBrains.EvilCase.Domain.Files;

/// <summary>
/// Where a version of a text comes from.
/// </summary>
[JsonConverter(typeof(StrictJsonStringEnumConverter<FileTextSource>))]
public enum FileTextSource
{
    /// <summary>
    /// The content of a text file, or a document the application converted by code.
    /// </summary>
    File = 0,

    /// <summary>
    /// A user wrote or corrected it in the application.
    /// </summary>
    Manual = 1,

    /// <summary>
    /// An API token supplied it.
    /// </summary>
    Api = 2,

    /// <summary>
    /// A model transcribed it.
    /// </summary>
    Model = 3,
}
