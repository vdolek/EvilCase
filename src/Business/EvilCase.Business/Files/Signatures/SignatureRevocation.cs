namespace EvilBrains.EvilCase.Business.Files.Signatures;

internal sealed record SignatureRevocation
{
    public required SignatureRevocationStatus Status { get; init; }

    /// <summary>
    /// When the status was asked for, UTC.
    /// </summary>
    public required DateTime Checked { get; init; }

    /// <summary>
    /// When the certificate was revoked, UTC; set where the status is Revoked and the issuer's signed revocation list states it.
    /// </summary>
    public DateTime? Revoked { get; init; }

    /// <summary>
    /// Whether the certificate was revoked only after <paramref name="timestamped"/>, the trusted timestamp over the signature.
    /// </summary>
    public bool IsRevokedAfter(DateTime? timestamped)
    {
        return this.Status == SignatureRevocationStatus.Revoked && this.Revoked > timestamped;
    }
}
