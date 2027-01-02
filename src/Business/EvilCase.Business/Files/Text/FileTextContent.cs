namespace EvilBrains.EvilCase.Business.Files.Text;

/// <summary>
/// What a text is made of, or why none is.
/// </summary>
internal readonly union FileTextContent(FilePartContent, FileTextOutcome);
