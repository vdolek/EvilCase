using System.Text.Json.Serialization;
using EvilBrains.EvilCase.Domain.Json;

namespace EvilBrains.EvilCase.Domain.Files;

/// <summary>
/// What a one-time file link does and what its target id names.
/// </summary>
[JsonConverter(typeof(StrictJsonStringEnumConverter<FileLinkKind>))]
public enum FileLinkKind
{
    /// <summary>
    /// Downloads a file version; the target is the file.
    /// </summary>
    Download = 0,

    /// <summary>
    /// Uploads a new file onto an act.
    /// </summary>
    ActUpload = 1,

    /// <summary>
    /// Uploads a new version of a file.
    /// </summary>
    VersionUpload = 2,

    /// <summary>
    /// Downloads the earlier revision of a PDF file version one of its signatures covers; the target is the file.
    /// </summary>
    SignedRevisionDownload = 3,

    /// <summary>
    /// Uploads the text of a file version or of a part inside it; the target is the file.
    /// </summary>
    TextUpload = 4,
}
