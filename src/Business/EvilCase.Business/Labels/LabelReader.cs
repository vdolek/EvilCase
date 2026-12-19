using EvilBrains.EvilCase.Api.Contract.Labels;
using EvilBrains.EvilCase.Data.DbContexts;
using Microsoft.EntityFrameworkCore;

namespace EvilBrains.EvilCase.Business.Labels;

internal sealed class LabelReader(IDbSession dbSession) : ILabelReader
{
    public async Task<LabelListResponse> ListLabels(CancellationToken token)
    {
        var items = await dbSession.Current.Labels
            .InListOrder()
            .AsCountedListItems()
            .ToListAsync(token);

        return new LabelListResponse { Items = items };
    }
}
