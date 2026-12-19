using EvilBrains.EvilCase.Api.Contract.Comments;
using EvilBrains.EvilCase.Business.Entities;
using EvilBrains.EvilCase.Data.DbContexts;
using EvilBrains.EvilCase.Domain.Users;
using Microsoft.EntityFrameworkCore;

namespace EvilBrains.EvilCase.Business.Comments;

internal sealed class CommentReader(IDbSession dbSession, IUserContext userContext) : ICommentReader
{
    public async Task<CommentListResponse?> ListCaseComments(Guid caseId, CancellationToken token)
    {
        var context = dbSession.Current;

        var caseExists = await context.Cases.Exists(caseId, token);
        if (!caseExists)
            return null;

        var items = await context.Comments
            .OnCase(caseId)
            .InDiaryOrder()
            .AsCommentItems(context.Users, userContext.UserId)
            .ToListAsync(token);

        return new CommentListResponse { Items = items };
    }

    public async Task<CommentListResponse?> ListActComments(Guid actId, CancellationToken token)
    {
        var context = dbSession.Current;

        var actExists = await context.Acts.Exists(actId, token);
        if (!actExists)
            return null;

        var items = await context.Comments
            .OnAct(actId)
            .InDiaryOrder()
            .AsCommentItems(context.Users, userContext.UserId)
            .ToListAsync(token);

        return new CommentListResponse { Items = items };
    }
}
