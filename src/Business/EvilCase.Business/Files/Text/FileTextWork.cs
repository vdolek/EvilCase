namespace EvilBrains.EvilCase.Business.Files.Text;

/// <summary>
/// The two queues in FileTexts, so that nothing waits for a model but what only a model reads.
/// </summary>
internal enum FileTextWork
{
    /// <summary>
    /// Code reads the file: it makes the text, or hands the file over to a model.
    /// </summary>
    Conversion = 0,

    Transcription = 1,
}
