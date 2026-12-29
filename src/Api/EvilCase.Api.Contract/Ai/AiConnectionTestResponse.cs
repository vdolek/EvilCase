namespace EvilBrains.EvilCase.Api.Contract.Ai;

/// <summary>
/// The provider answered and took the key; what it says about the two chosen models.
/// </summary>
public sealed record AiConnectionTestResponse
{
    public required AiModelCheck FastModel { get; init; }

    public required AiModelCheck StrongModel { get; init; }
}
