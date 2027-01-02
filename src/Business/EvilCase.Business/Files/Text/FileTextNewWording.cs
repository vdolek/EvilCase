using EvilBrains.EvilCase.Domain.Files;

namespace EvilBrains.EvilCase.Business.Files.Text;

/// <summary>
/// A text to store and where it comes from.
/// </summary>
internal sealed record FileTextNewWording
{
    public required string Text { get; init; }

    public required FileTextSource Source { get; init; }

    public string? Model { get; init; }

    public string? PromptVersion { get; init; }
}
