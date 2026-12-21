namespace EvilBrains.EvilCase.Business.Files.Signatures;

/// <summary>
/// The verification a check runs, the one the preview of the file's type runs.
/// </summary>
internal enum FileSignatureCheckKind
{
    /// <summary>
    /// The ISDS seal of a data message (zfo).
    /// </summary>
    DataMessage = 0,

    /// <summary>
    /// The signers of a signed file (p7m, p7s) or a PDF.
    /// </summary>
    Signers = 1,
}
