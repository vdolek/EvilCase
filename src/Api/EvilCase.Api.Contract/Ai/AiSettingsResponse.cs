using EvilBrains.EvilCase.Domain.Ai;

namespace EvilBrains.EvilCase.Api.Contract.Ai;

public sealed record AiSettingsResponse
{
    public required bool IsEnabled { get; init; }

    public required AiProvider Provider { get; init; }

    /// <summary>
    /// Null while no key is stored.
    /// </summary>
    public AiKeyInfo? Key { get; init; }

    /// <summary>
    /// USD one spend period may cost.
    /// </summary>
    public required decimal MonthlyCap { get; init; }

    /// <summary>
    /// The spend period repeats monthly from here, by Prague clocks.
    /// </summary>
    public required DateTime PeriodStart { get; init; }

    /// <summary>
    /// The id of a model; missing from <see cref="Models"/> once the application lost its price.
    /// </summary>
    public required string FastModel { get; init; }

    /// <inheritdoc cref="FastModel"/>
    public required string StrongModel { get; init; }

    /// <summary>
    /// Which of the two reads a PDF or an image on its own after the upload.
    /// </summary>
    public required AiModelTier TranscriptionModel { get; init; }

    /// <summary>
    /// Whether every new text of a file is checked for instructions meant for an AI.
    /// </summary>
    public required bool IsScreeningEnabled { get; init; }

    /// <summary>
    /// Why the provider refuses every call; null while it answers.
    /// </summary>
    public AiProviderStop? ProviderStop { get; init; }

    /// <summary>
    /// The models to choose from.
    /// </summary>
    public required IReadOnlyList<AiModelItem> Models { get; init; }
}
