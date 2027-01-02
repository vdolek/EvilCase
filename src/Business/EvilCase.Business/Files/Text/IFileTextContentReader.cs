using EvilBrains.EvilCase.Data.Entities;

namespace EvilBrains.EvilCase.Business.Files.Text;

internal interface IFileTextContentReader
{
    /// <summary>
    /// The content of the file version, or of the part inside it.
    /// </summary>
    public Task<FileTextContent> ReadContent(FileText text, CancellationToken token);
}
