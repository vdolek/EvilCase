namespace EvilBrains.EvilCase.Business.Files.Text;

/// <summary>
/// How the text of a format is made.
/// </summary>
internal enum FileTextFormat
{
    /// <summary>
    /// The application makes no text of the format.
    /// </summary>
    None = 0,

    /// <summary>
    /// The content is the text.
    /// </summary>
    PlainText = 1,

    Word = 2,

    Workbook = 3,

    Pdf = 4,

    Image = 5,

    DataMessage = 6,

    Email = 7,

    Archive = 8,

    /// <summary>
    /// A signature that carries the file it signs.
    /// </summary>
    SignedFile = 9,
}
