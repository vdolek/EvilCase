using EvilBrains.EvilCase.Data.Entities;

namespace EvilBrains.EvilCase.Business.Files.Text;

internal interface IFileTextProcessor
{
    /// <summary>
    /// Makes the text a worker took, in the tenant and as the user of its row. A failure that can pass puts it back for
    /// another attempt.
    /// </summary>
    public Task ProcessFileText(FileText text, CancellationToken token);
}
