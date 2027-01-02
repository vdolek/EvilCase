using EvilBrains.EvilCase.Domain.Files;

namespace EvilBrains.EvilCase.Business.Files.Text;

/// <summary>
/// What breaks the form of a written text, with the page count it was checked against.
/// </summary>
public sealed record FileTextFormProblem(FileTextFormFailure Failure, int? PageCount);
