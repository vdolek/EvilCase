// The standard constructors are omitted on purpose: a refusal always has its reason.
#pragma warning disable RCS1194

namespace EvilBrains.EvilCase.Business.Ai;

/// <summary>
/// The settings of the tenant do not allow the call; the provider was not asked.
/// </summary>
public sealed class AiRefusedException(AiRefusal refusal) : Exception($"The AI call was refused: {refusal}.")
{
    public AiRefusal Refusal { get; } = refusal;
}
