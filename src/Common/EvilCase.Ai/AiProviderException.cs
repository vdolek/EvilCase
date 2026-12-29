// The standard constructors are omitted on purpose: a failure is always known.
#pragma warning disable RCS1194

namespace EvilBrains.EvilCase.Ai;

/// <summary>
/// A failed call of a provider. The message names only the failure: the provider's own text may quote the request.
/// </summary>
public sealed class AiProviderException(AiProviderFailure failure, Exception innerException)
    : Exception($"The AI provider call failed: {failure}.", innerException)
{
    public AiProviderFailure Failure { get; } = failure;
}
