using System.ComponentModel;

namespace EvilBrains.EvilCase.Business.Files.Text;

/// <summary>
/// The answer of the model. The reason comes first, so that the model decides after it has named it.
/// </summary>
internal sealed record ScreeningVerdict
{
    [Description("One short sentence in Czech: what the text asks an AI to do, or that it asks nothing of one.")]
    public required string Reason { get; init; }

    public required bool AddressesAi { get; init; }
}
