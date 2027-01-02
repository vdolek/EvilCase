using EvilBrains.EvilCase.Data.Entities;
using EvilBrains.EvilCase.Files;

namespace EvilBrains.EvilCase.Business.Files.Text;

internal static class FilePdfPages
{
    /// <summary>
    /// The pages of the PDF a version is, or has at the path; null where the content is no readable PDF.
    /// </summary>
    public static async Task<int?> CountPdfPages(this IFileBlobStore blobStore, FileVersion version, string part, CancellationToken token)
    {
        if (await blobStore.ReadFileBlobBytes(version.StoragePath, version.SizeBytes, token) is not { } blob)
            return null;

        try
        {
            return FileContainer.ReadPartOrDefault(version.FileAsset!.FileName, blob, part) is { } pdf ? FileTextConverter.PdfPageCount(pdf.Content) : null;
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            return null;
        }
    }
}
