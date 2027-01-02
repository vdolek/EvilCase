using EvilBrains.EvilCase.Api.Contract.Files;

namespace EvilBrains.EvilCase.Business.Files.Text;

/// <summary>
/// A wording with one page of its text.
/// </summary>
internal sealed record FileTextWording
{
    public required FileTextVersionItem Item { get; init; }

    public required string Text { get; init; }
}
