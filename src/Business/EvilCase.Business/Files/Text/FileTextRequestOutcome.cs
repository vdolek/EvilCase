namespace EvilBrains.EvilCase.Business.Files.Text;

public enum FileTextRequestOutcome
{
    Queued = 0,

    FileNotFound = 1,

    PartNotFound = 2,

    /// <summary>
    /// Only the page of a PDF that has a text is transcribed alone.
    /// </summary>
    PageNotFound = 3,

    /// <summary>
    /// Only a model reads the file and the tenant's AI assistant is off.
    /// </summary>
    AiDisabled = 4,

    /// <summary>
    /// The PDF is longer than a model transcribes.
    /// </summary>
    TooManyPages = 5,

    /// <summary>
    /// A model transcribes the file as another request asked.
    /// </summary>
    Running = 6,
}
