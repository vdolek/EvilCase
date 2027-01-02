namespace EvilBrains.EvilCase.Business.Files.Text;

/// <summary>
/// The queues, so that nothing waits for a model but what only a model does.
/// </summary>
internal enum FileTextWork
{
    /// <summary>
    /// Code reads the file: it makes the text, or hands the file over to a model.
    /// </summary>
    Conversion = 0,

    Transcription = 1,

    /// <summary>
    /// A model checks a wording for instructions meant for an AI.
    /// </summary>
    Screening = 2,
}
