namespace EvilBrains.EvilCase.Api.Contract.Files;

/// <summary>
/// The first verification of a file version's signature that judged it valid or invalid; it never changes afterwards.
/// </summary>
public sealed record FirstSignatureVerification
{
    /// <summary>
    /// When it was verified, UTC.
    /// </summary>
    public required DateTime Verified { get; init; }

    /// <summary>
    /// Whether the signature was valid; for a signed file, whether every signer was.
    /// </summary>
    public required bool Valid { get; init; }
}
