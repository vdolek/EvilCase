namespace EvilBrains.EvilCase.Business.Export;

internal sealed record ExportedFirstVerification
{
    public required DateTime Verified { get; init; }

    public required bool Valid { get; init; }
}
