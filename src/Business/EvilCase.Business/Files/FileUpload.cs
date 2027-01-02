namespace EvilBrains.EvilCase.Business.Files;

public sealed record FileUpload
{
    public required string FileName { get; init; }

    /// <summary>
    /// Never derived from the file extension (SDD-012).
    /// </summary>
    public required string? MediaType { get; init; }

    public required Stream Content { get; init; }

    /// <summary>
    /// No model makes the text of the file or of a part inside it; the uploader supplies it, or asks for it later.
    /// </summary>
    public bool WithoutModel { get; init; }
}
