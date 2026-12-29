namespace EvilBrains.EvilCase.Business.Ai;

internal interface IAiKeyReader
{
    /// <summary>
    /// The tenant's key in plain text, null when none is stored or it does not open.
    /// </summary>
    public Task<string?> ReadKey(CancellationToken token);
}
