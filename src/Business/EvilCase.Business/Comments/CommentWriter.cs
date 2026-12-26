using EvilBrains.EvilCase.Api.Contract.Comments;
using EvilBrains.EvilCase.Business.Entities;
using EvilBrains.EvilCase.Data.DbContexts;
using EvilBrains.EvilCase.Data.Entities;
using EvilBrains.EvilCase.Domain.Users;
using Microsoft.EntityFrameworkCore;

namespace EvilBrains.EvilCase.Business.Comments;

internal sealed class CommentWriter(IDbSession dbSession, IUserContext userContext) : ICommentWriter
{
    public async Task<CommentWriteOutcome> AddCaseComment(Guid caseId, CommentEditRequest request, CancellationToken token)
    {
        var context = dbSession.Current;
        var comment = new Comment { CaseId = caseId, Body = request.Body.Trim() };

        var caseExists = await context.Cases.Exists(caseId, token);
        if (!caseExists)
            return CommentWriteOutcome.NotFound;

        context.Comments.Add(comment);
        await context.SaveChangesAsync(token);
        return CommentWriteOutcome.Written;
    }

    public async Task<CommentWriteOutcome> UpdateCaseComment(Guid caseId, Guid commentId, CommentEditRequest request, CancellationToken token)
    {
        var comments = dbSession.Current.Comments.OnCase(caseId).WithId(commentId);

        return await this.UpdateComment(comments, request.Body.Trim(), token);
    }

    public async Task<CommentWriteOutcome> DeleteCaseComment(Guid caseId, Guid commentId, CancellationToken token)
    {
        var comments = dbSession.Current.Comments.OnCase(caseId).WithId(commentId);

        return await this.DeleteComment(comments, token);
    }

    public async Task<CommentWriteOutcome> AddActComment(Guid actId, CommentEditRequest request, CancellationToken token)
    {
        var context = dbSession.Current;
        var comment = new Comment { ActId = actId, Body = request.Body.Trim() };

        var actExists = await context.Acts.Exists(actId, token);
        if (!actExists)
            return CommentWriteOutcome.NotFound;

        context.Comments.Add(comment);
        await context.SaveChangesAsync(token);
        return CommentWriteOutcome.Written;
    }

    public async Task<CommentWriteOutcome> UpdateActComment(Guid actId, Guid commentId, CommentEditRequest request, CancellationToken token)
    {
        var comments = dbSession.Current.Comments.OnAct(actId).WithId(commentId);

        return await this.UpdateComment(comments, request.Body.Trim(), token);
    }

    public async Task<CommentWriteOutcome> DeleteActComment(Guid actId, Guid commentId, CancellationToken token)
    {
        var comments = dbSession.Current.Comments.OnAct(actId).WithId(commentId);

        return await this.DeleteComment(comments, token);
    }

    private async Task<CommentWriteOutcome> UpdateComment(IQueryable<Comment> comments, string body, CancellationToken token)
    {
        var userId = userContext.UserId;

        var outcome = await this.Authorize(comments, token);
        if (outcome != CommentWriteOutcome.Written)
            return outcome;

        var rows = await comments
            .Where(comment => comment.UserId == userId)
            .ExecuteUpdateAsync(setters => setters.SetProperty(static comment => comment.Body, body), token);

        return rows == 0 ? CommentWriteOutcome.NotFound : CommentWriteOutcome.Written;
    }

    private async Task<CommentWriteOutcome> DeleteComment(IQueryable<Comment> comments, CancellationToken token)
    {
        var userId = userContext.UserId;

        var outcome = await this.Authorize(comments, token);
        if (outcome != CommentWriteOutcome.Written)
            return outcome;

        var rows = await comments
            .Where(comment => comment.UserId == userId)
            .ExecuteDeleteAsync(token);

        return rows == 0 ? CommentWriteOutcome.NotFound : CommentWriteOutcome.Written;
    }

    /// <summary>
    /// The write repeats the author filter; this read only picks the outcome.
    /// </summary>
    private async Task<CommentWriteOutcome> Authorize(IQueryable<Comment> comments, CancellationToken token)
    {
        var authorId = await comments
            .Select(static comment => (Guid?)comment.UserId)
            .SingleOrDefaultAsync(token);

        if (authorId is null)
            return CommentWriteOutcome.NotFound;

        return authorId == userContext.UserId ? CommentWriteOutcome.Written : CommentWriteOutcome.NotAuthor;
    }
}
