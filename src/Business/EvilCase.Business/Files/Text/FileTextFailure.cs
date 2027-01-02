namespace EvilBrains.EvilCase.Business.Files.Text;

public enum FileTextFailure
{
    /// <summary>
    /// The file or the version is unknown.
    /// </summary>
    FileNotFound = 0,

    TextVersionNotFound = 1,

    PageNotFound = 2,

    /// <summary>
    /// The version has no such part, or it is not unpacked yet.
    /// </summary>
    PartNotFound = 3,
}
