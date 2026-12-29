using EvilBrains.EvilCase.Domain.Ai;

namespace EvilBrains.EvilCase.Ai;

/// <summary>
/// The models of one provider the application has a price for; no other one is offered or called.
/// </summary>
public sealed record AiModelOffer
{
    /// <summary>
    /// The id of the fast model a new tenant starts with.
    /// </summary>
    public required string DefaultFastModel { get; init; }

    /// <summary>
    /// The id of the strong model a new tenant starts with.
    /// </summary>
    public required string DefaultStrongModel { get; init; }

    public required IReadOnlyList<AiModel> Models { get; init; }

    public AiModel? FindModel(string modelId)
    {
        return this.Models.SingleOrDefault(model => string.Equals(model.Id, modelId, StringComparison.Ordinal));
    }
}
