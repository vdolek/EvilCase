using EvilBrains.EvilCase.Domain.Files;

namespace EvilBrains.EvilCase.Business.Files.Links;

/// <summary>
/// What a used link names: the request that presented it runs as this user in this tenant.
/// </summary>
public sealed record ConsumedFileLink
{
    public required Guid TenantId { get; init; }

    public required Guid UserId { get; init; }

    public required FileLinkKind Kind { get; init; }

    public required Guid TargetId { get; init; }

    public int? Version { get; init; }

    /// <summary>
    /// The signature whose signed revision a <see cref="FileLinkKind.SignedRevisionDownload"/> serves.
    /// </summary>
    public int? Signature { get; init; }

    /// <summary>
    /// The path of the part inside the file a <see cref="FileLinkKind.Download"/> serves; null for the file itself.
    /// </summary>
    public string? Part { get; init; }
}
