namespace EvilBrains.EvilCase.Business.Files.Signatures;

/// <summary>
/// A stored version whose signature is verified in the background, in the tenant and as the user that stored it.
/// </summary>
internal sealed record FileSignatureCheck
{
    public required Guid TenantId { get; init; }

    public required Guid UserId { get; init; }

    public required Guid FileId { get; init; }

    public required int Version { get; init; }

    public required FileSignatureCheckKind Kind { get; init; }
}
