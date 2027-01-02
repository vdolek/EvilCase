namespace EvilBrains.EvilCase.Business.Files.Text;

public enum FileTextWriteFailure
{
    FileNotFound = 0,

    PartNotFound = 1,

    TextVersionNotFound = 2,

    /// <summary>
    /// The caller wrote the text for a version that is not the current one any more.
    /// </summary>
    VersionNotCurrent = 3,

    /// <summary>
    /// The text of a text file is its content.
    /// </summary>
    TextFile = 4,

    /// <summary>
    /// A container gets a text only after its parts are known.
    /// </summary>
    NotUnpacked = 5,

    Empty = 6,

    TooLong = 7,
}
