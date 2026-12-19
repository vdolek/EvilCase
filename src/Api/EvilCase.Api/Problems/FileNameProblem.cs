using EvilBrains.EvilCase.Api.Contract.Files;

namespace EvilBrains.EvilCase.Api.Problems;

internal static class FileNameProblem
{
    /// <summary>
    /// The name an upload or a rename stores, with the problem where that name breaks the rules (SDD-012).
    /// </summary>
    public static (string StoredName, ApiProblem? Problem) Check(string fileName)
    {
        var storedName = FileNameRules.StoredName(fileName);

        return (storedName, FileNameRules.Violation(storedName) is { } violation ? ApiProblem.Invalid("fileName", violation) : null);
    }
}
