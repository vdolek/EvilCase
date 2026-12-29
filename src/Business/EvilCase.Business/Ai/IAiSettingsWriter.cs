using EvilBrains.EvilCase.Api.Contract.Ai;
using EvilBrains.EvilCase.Business.Entities;

namespace EvilBrains.EvilCase.Business.Ai;

public interface IAiSettingsWriter
{
    public Task<AiSettingsUpdateOutcome> UpdateSettings(AiSettingsEditRequest request, CancellationToken token);

    /// <summary>
    /// Asks the provider first; a refused or unverified key is not stored.
    /// </summary>
    public Task<AiKeySaveOutcome> SaveKey(AiKeyEditRequest request, CancellationToken token);

    /// <summary>
    /// Switches the AI assistant off too.
    /// </summary>
    public Task<DeleteOutcome> DeleteKey(CancellationToken token);
}
