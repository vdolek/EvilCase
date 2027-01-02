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

    /// <summary>
    /// A call that passed also ends a stop of the provider.
    /// </summary>
    public Task RecordCall(AiPurpose purpose, AiProvider provider, AiModel model, AiTokens tokens, CancellationToken token);

    /// <summary>
    /// Keeps why the provider refuses every call, for the settings to show.
    /// </summary>
    public Task RecordStop(AiProviderStop stop, CancellationToken token);
}
