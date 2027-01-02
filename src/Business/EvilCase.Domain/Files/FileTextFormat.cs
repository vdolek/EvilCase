using System.Text.Json.Serialization;
using EvilBrains.EvilCase.Domain.Json;

namespace EvilBrains.EvilCase.Domain.Files;

/// <summary>
/// How the text of a format is made.
/// </summary>
[JsonConverter(typeof(StrictJsonStringEnumConverter<FileTextFormat>))]
public enum FileTextFormat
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
