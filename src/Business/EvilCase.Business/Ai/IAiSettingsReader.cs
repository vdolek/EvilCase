using EvilBrains.EvilCase.Api.Contract.Ai;

namespace EvilBrains.EvilCase.Business.Ai;

public interface IAiSettingsReader
{
    public Task<AiSettingsResponse> ReadSettings(CancellationToken token);
}
