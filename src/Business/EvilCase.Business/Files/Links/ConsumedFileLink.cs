namespace EvilBrains.EvilCase.Business.Files.Links;

/// <summary>
/// What a used link names: the request that presented it runs as this user in this tenant.
/// </summary>
public sealed record ConsumedFileLink : FileLinkTarget
{
    public required Guid TenantId { get; init; }

    public required Guid UserId { get; init; }
}
