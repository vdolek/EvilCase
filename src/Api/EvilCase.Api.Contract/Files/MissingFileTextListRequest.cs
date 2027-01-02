using EvilBrains.EvilCase.Api.Contract.Lists;

namespace EvilBrains.EvilCase.Api.Contract.Files;

public sealed record MissingFileTextListRequest : ListRequest
{
    /// <summary>
    /// Narrows the list to the files of this case; cases below it are left out.
    /// </summary>
    public Guid? CaseId { get; init; }
}
