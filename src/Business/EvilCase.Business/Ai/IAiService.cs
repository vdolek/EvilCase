using EvilBrains.EvilCase.Domain.Ai;
using Microsoft.Extensions.AI;

namespace EvilBrains.EvilCase.Business.Ai;

/// <summary>
/// The only way a feature reaches a model.
/// </summary>
public interface IAiService
{
    /// <summary>
    /// A client of the tenant's model for the purpose. Before every call it checks that the AI is on and the cap is not
    /// reached, limits the answer, and afterwards records the usage under the current user.
    /// </summary>
    /// <exception cref="AiRefusedException">The settings do not allow a call; every call of the client can throw it too.</exception>
    public Task<IChatClient> CreateClient(AiPurpose purpose, AiModelTier tier, CancellationToken token);
}
