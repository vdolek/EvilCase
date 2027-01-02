namespace EvilBrains.EvilCase.Api.Contract.Files;

public sealed record FileTextWriteRequest
{
    /// <summary>
    /// The whole text, in the form of a transcript (SDD-012).
    /// </summary>
    public required string Text { get; init; }
}
