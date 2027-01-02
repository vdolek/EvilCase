using EvilBrains.EvilCase.Domain.Files;

namespace EvilBrains.EvilCase.Business.Files.Links;

/// <summary>
/// What a one-time link does and with what.
/// </summary>
public record FileLinkTarget
{
    public required FileLinkKind Kind { get; init; }

    public required Guid TargetId { get; init; }

    /// <summary>
    /// The version a download or a text upload names.
    /// </summary>
    public int? Version { get; init; }

    /// <summary>
    /// The signature a <see cref="FileLinkKind.SignedRevisionDownload"/> names.
    /// </summary>
    public int? Signature { get; init; }

    /// <summary>
    /// The path of the part inside the file a <see cref="FileLinkKind.Download"/> serves or a <see cref="FileLinkKind.TextUpload"/>
    /// writes the text of; null for the file itself.
    /// </summary>
    public string? Part { get; init; }

    /// <summary>
    /// No model makes the text of the uploaded file.
    /// </summary>
    public bool WithoutModel { get; init; }
}
