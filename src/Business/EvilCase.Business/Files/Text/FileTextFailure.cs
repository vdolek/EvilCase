namespace EvilBrains.EvilCase.Business.Files.Text;

public enum FileTextFailure
{
    /// <summary>
    /// The file or the version is unknown.
    /// </summary>
    FileNotFound = 0,

    TextVersionNotFound = 1,

    PageNotFound = 2,
}
