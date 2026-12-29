using EvilBrains.EvilCase.Api.Contract.Ai;

namespace EvilBrains.EvilCase.Business.Ai;

public interface IAiUsageReader
{
    public Task<AiUsageResponse> ReadUsage(AiUsageRequest request, CancellationToken token);
}
