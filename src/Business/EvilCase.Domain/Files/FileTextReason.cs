using System.Text.Json.Serialization;
using EvilBrains.EvilCase.Domain.Json;

namespace EvilBrains.EvilCase.Domain.Files;

/// <summary>
/// Why a file version has no text, or why its last run left the text it had.
/// </summary>
[JsonConverter(typeof(StrictJsonStringEnumConverter<FileTextReason>))]
public enum FileTextReason
{
    /// <summary>
    /// Only a model reads the format and none was asked to.
    /// </summary>
    WithoutModel = 0,

    /// <summary>
    /// The version was uploaded before the application stored texts. Never stored: such a version has no row.
    /// </summary>
    UploadedEarlier = 1,

    /// <summary>
    /// The content does not parse as its extension says, or is protected by a password.
    /// </summary>
    Damaged = 2,

    /// <summary>
    /// The file is over the size whose text is read.
    /// </summary>
    TooLarge = 3,

    /// <summary>
    /// Every attempt failed.
    /// </summary>
    RepeatedFailure = 4,
}
