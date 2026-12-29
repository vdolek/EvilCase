using EvilBrains.EvilCase.Domain.Ai;

namespace EvilBrains.EvilCase.Business.Ai;

/// <summary>
/// What the tenant may spend and has spent.
/// </summary>
internal interface IAiLedger
{
    /// <summary>
    /// Counts what is recorded: calls running at the same time can pass together and exceed the cap by their price.
    /// </summary>
    /// <exception cref="AiRefusedException">The AI is off or the cap of the current period is reached.</exception>
    public Task EnsureCallAllowed(CancellationToken token);

    public Task RecordCall(AiPurpose purpose, AiProvider provider, AiModel model, AiTokens tokens, CancellationToken token);
}
