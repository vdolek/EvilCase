using EvilBrains.EvilCase.Domain.Ai;

namespace EvilBrains.EvilCase.Business.Ai;

/// <summary>
/// Who calls which model and what for.
/// </summary>
internal sealed record AiCall
{
    public required Guid TenantId { get; init; }

    public required Guid UserId { get; init; }

    public required AiPurpose Purpose { get; init; }

    public required AiProvider Provider { get; init; }

    public required AiModel Model { get; init; }
}
