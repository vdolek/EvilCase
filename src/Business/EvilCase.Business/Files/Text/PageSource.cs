using System.Diagnostics.CodeAnalysis;
using Microsoft.Extensions.AI;
using UglyToad.PdfPig;

namespace EvilBrains.EvilCase.Business.Files.Text;

/// <summary>
/// The pages of a PDF, or a picture as the only one, each the way a model gets it.
/// </summary>
[SuppressMessage("Design", "MA0182:Avoid unused internal types", Justification = "The evals send the pages")]
internal sealed class PageSource : IDisposable
{
    private readonly byte[] content;

    private readonly PdfDocument? document;

    private readonly DataContent? image;

    // The reader of PDF reads one page at a time.
    private readonly Lock gate = new();

    private PageSource(byte[] content, PdfDocument? document, DataContent? image)
    {
        this.content = content;
        this.document = document;
        this.image = image;
    }

    public int Count => this.document?.NumberOfPages ?? 1;

    /// <summary>
    /// Throws where the content does not parse as the format says.
    /// </summary>
    public static PageSource Open(FileTextFormat format, byte[] content)
    {
        return format == FileTextFormat.Pdf
            ? new PageSource(content, PdfDocument.Open(content), image: null)
            : new PageSource(content, document: null, PageImage.Prepare(content));
    }

    /// <summary>
    /// The page, from 1. Throws where it does not read.
    /// </summary>
    public DataContent Read(int page)
    {
        if (this.image is not null)
            return this.image;

        lock (this.gate)
            return PdfPageContent.Read(this.document!, this.content, page);
    }

    public void Dispose()
    {
        this.document?.Dispose();
    }
}
