using EvilBrains.EvilCase.Api.Contract.Comments;

namespace EvilBrains.EvilCase.Business.Comments;

public interface ICommentReader
{
    public Task<CommentListResponse?> ListCaseComments(Guid caseId, CancellationToken token);

    public Task<CommentListResponse?> ListActComments(Guid actId, CancellationToken token);
}
