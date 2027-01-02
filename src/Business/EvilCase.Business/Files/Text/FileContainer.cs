using System.Diagnostics;
using EvilBrains.EvilCase.Domain.Files;
using EvilBrains.EvilCase.Formats;

namespace EvilBrains.EvilCase.Business.Files.Text;

/// <summary>
/// A file that carries other files: a data message, an e-mail, an archive or a signed file.
/// </summary>
internal static class FileContainer
{
    /// <summary>
    /// The most parts of a file version, at every level together.
    /// </summary>
    public const int MaxParts = ArchiveFile.MaxEntries;

    /// <summary>
    /// The most bytes the parts of a file version may unpack to together.
    /// </summary>
    public const long MaxPartBytes = ArchiveFile.MaxUncompressedBytes;

    /// <summary>
    /// The text of the container itself, its envelope or its list of files, and the parts within the budget.
    /// </summary>
    public static FileTextOutcome Unpack(FileTextFormat format, string fileName, byte[] content, FilePartBudget budget)
    {
        return format switch
        {
            FileTextFormat.DataMessage => DataMessageZfo.ParseOrDefault(content) is { } message
                ? WithParts(ContainerMarkdown.OfDataMessage(message), Numbered(message.Attachments), unlisted: 0, budget)
                : FileTextOutcome.Unreadable(FileTextReason.Damaged),
            FileTextFormat.Email => EmailFile.ReadOrDefault(fileName, content) is { } email
                ? WithParts(ContainerMarkdown.OfEmail(email), Attached(email.Message.Attachments), unlisted: 0, budget)
                : FileTextOutcome.Unreadable(FileTextReason.Damaged),
            FileTextFormat.Archive => ArchiveFile.ListOrDefault(content) is { } listing
                ? WithParts(
                    ContainerMarkdown.OfFiles(listing.Items.Select(static item => item.Path)),
                    [.. listing.Items.Select(static (item, index) => new FilePart(index + 1, item.Path, item.Size))],
                    listing.UnlistedItems,
                    budget)
                : FileTextOutcome.Unreadable(FileTextReason.Damaged),
            FileTextFormat.SignedFile => OfSignedFile(fileName, content, budget),
            FileTextFormat.None or FileTextFormat.PlainText or FileTextFormat.Word or FileTextFormat.Workbook or FileTextFormat.Pdf or FileTextFormat.Image => throw new UnreachableException(),
            _ => throw new UnreachableException(),
        };
    }

    /// <summary>
    /// The content of a part, read out of the files it is nested in; null where one of them cannot be read any more.
    /// </summary>
    public static FilePartContent? ReadPartOrDefault(string fileName, byte[] content, string path)
    {
        var part = new FilePartContent(fileName, content);

        foreach (var number in FilePartPath.Numbers(path))
        {
            if (ReadItemOrDefault(part, number) is not { } item)
                return null;

            part = item;
        }

        return part;
    }

    private static FilePartContent? ReadItemOrDefault(FilePartContent container, int number)
    {
        var (fileName, content) = container;

        InnerFile? item = FileTextFormats.Of(fileName) switch
        {
            FileTextFormat.DataMessage => DataMessageZfo.ParseOrDefault(content)?.Attachments.ElementAtOrDefault(number - 1),
            FileTextFormat.Email => EmailFile.ReadAttachmentOrDefault(fileName, content, number),
            FileTextFormat.Archive => ArchiveFile.ReadItemOrDefault(content, number),
            FileTextFormat.SignedFile => SignedContentOrDefault(fileName, content),
            FileTextFormat.None or FileTextFormat.PlainText or FileTextFormat.Word or FileTextFormat.Workbook or FileTextFormat.Pdf or FileTextFormat.Image => null,
            _ => throw new UnreachableException(),
        };

        return item is null ? null : new FilePartContent(item.Name, item.Content);
    }

    private static FileTextOutcome OfSignedFile(string fileName, byte[] content, FilePartBudget budget)
    {
        if (SignedData.ParseOrDefault(content) is not { } signed)
            return FileTextOutcome.Unreadable(FileTextReason.Damaged);

        // A detached signature carries no file.
        if (signed.Content is null)
            return new FileTextOutcome { State = FileTextState.NoText };

        var signedFile = SignedContentOrDefault(fileName, content)!;

        return WithParts(ContainerMarkdown.OfFiles([signedFile.Name]), Numbered([signedFile]), unlisted: 0, budget);
    }

    // The signed file is named as its signature without its extension, by what its content shows where that names no type.
    private static ArchiveEntry? SignedContentOrDefault(string fileName, byte[] content)
    {
        if (SignedData.ParseOrDefault(content)?.Content is not { } signed)
            return null;

        var name = Path.GetFileNameWithoutExtension(fileName);

        if (FileTextFormats.Of(name) == FileTextFormat.None
            && FileTypeDetection.ExtensionOrDefault(signed) is { } extension
            && !name.EndsWith("." + extension, StringComparison.OrdinalIgnoreCase))
        {
            name = $"{name}.{extension}";
        }

        return new ArchiveEntry(name, name, signed);
    }

    private static List<FilePart> Numbered(IEnumerable<InnerFile> files)
    {
        return files
            .Select(static (file, index) => new FilePart(index + 1, file.Name, file.Content.Length))
            .ToList();
    }

    // A picture the body shows stands in its text; the numbers count it, as the preview lists it.
    private static List<FilePart> Attached(IEnumerable<EmailAttachment> attachments)
    {
        return attachments
            .Index()
            .Where(static attachment => !attachment.Item.IsInline)
            .Select(static attachment => new FilePart(attachment.Index + 1, attachment.Item.Name, attachment.Item.Size))
            .ToList();
    }

    private static FileTextOutcome WithParts(string text, List<FilePart> parts, int unlisted, FilePartBudget budget)
    {
        var left = budget.SizeBytes;
        var unpacked = new List<FilePart>();

        foreach (var part in parts)
        {
            if (unpacked.Count == budget.Count)
                break;

            if (part.SizeBytes > left)
                continue;

            left -= part.SizeBytes;
            unpacked.Add(part);
        }

        var leftOut = parts.Count - unpacked.Count + unlisted;

        if (leftOut > 0)
            text += string.Create(CultureInfo.InvariantCulture, $"\n\n[nerozbalených souborů: {leftOut}]");

        return string.IsNullOrWhiteSpace(text)
            ? new FileTextOutcome { State = FileTextState.NoText }
            : FileTextOutcome.Done(FileTextForm.Normalize(text.Trim())) with { Parts = unpacked, LeftOutParts = leftOut };
    }
}
