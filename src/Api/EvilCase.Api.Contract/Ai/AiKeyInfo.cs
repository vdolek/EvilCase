namespace EvilBrains.EvilCase.Api.Contract.Ai;

/// <summary>
/// All any response ever says about the stored key.
/// </summary>
public sealed record AiKeyInfo
{
    /// <summary>
    /// The last four characters.
    /// </summary>
    public required string Hint { get; init; }

    public required DateTime Saved { get; init; }
}
