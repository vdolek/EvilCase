namespace EvilBrains.EvilCase.Api.Contract.Files;

public static class FileLimits
{
    public const long MaxUploadBytes = 150L * 1024 * 1024;

    /// <summary>
    /// The whole multipart request, the envelope around the file included. Kestrel's default caps a
    /// request at 30 MB, so the upload names its own.
    /// </summary>
    public const long MaxUploadRequestBytes = MaxUploadBytes + (1024 * 1024);

    /// <summary>
    /// Mirrors <c>FileAsset.FileName</c>'s <c>MaxLength</c>.
    /// </summary>
    public const int MaxFileNameLength = 256;

    /// <summary>
    /// Mirrors <c>FileVersion.MediaType</c>'s <c>MaxLength</c>.
    /// </summary>
    public const int MaxMediaTypeLength = 128;

    /// <summary>
    /// The largest data message (ZFO) whose content is read: previewed and its signature verified.
    /// </summary>
    public const long MaxDataMessageBytes = 150L * 1024 * 1024;

    /// <summary>
    /// The largest other file whose content the server reads: a signed file (p7m, p7s) and the file a detached
    /// signature is verified against, a file whose text is read.
    /// </summary>
    public const long MaxReadBytes = 30 * 1024 * 1024;

    /// <summary>
    /// The characters one page of a file's text carries.
    /// </summary>
    public const int TextPageLength = 50_000;

    /// <summary>
    /// The most characters of a text a user or a token writes.
    /// </summary>
    public const int MaxTextLength = 2_000_000;

    /// <summary>
    /// The most bytes of such a text in UTF-8, with a byte order mark.
    /// </summary>
    public const int MaxTextBytes = (4 * MaxTextLength) + 3;

    /// <summary>
    /// The JSON request that carries such a text, with the escapes of its characters.
    /// </summary>
    public const int MaxTextRequestBytes = 2 * MaxTextBytes;

    /// <summary>
    /// The most signers a signed file may carry for them to be listed.
    /// </summary>
    public const int MaxSigners = 50;
}
