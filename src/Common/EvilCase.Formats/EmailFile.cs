using System.Text;
using System.Text.RegularExpressions;
using EvilBrains.EvilCase.Api.Contract.Files;
using MimeKit;
using MimeKit.IO;
using MsgReader.Outlook;

namespace EvilBrains.EvilCase.Formats;

/// <summary>
/// Reads an e-mail for the preview: a name ending in .msg as an Outlook message, any other as a MIME message (eml).
/// </summary>
public static partial class EmailFile
{
    private const int MaxBodyLength = 200000;

    private const int MaxMsgDepth = 64;

    private const string UnnamedAttachment = "příloha";

    [GeneratedRegex("""cid:(?<id>[^"'<>()\s]+)""", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 5000)]
    private static partial Regex ContentReference { get; }

    /// <summary>
    /// The message, or <see langword="null"/> for content its reader cannot read. A message without a text body gets
    /// its HTML body as text from <paramref name="htmlToText"/>.
    /// </summary>
    public static async Task<EmailPreview?> ParseOrDefault(string fileName, byte[] content, Func<string, Task<string>> htmlToText)
    {
        if (ReadOrDefault(fileName, content) is not { } read)
            return null;

        var body = read.Message.Body;

        if (body.Length == 0 && read.Html is { Length: > 0 } html)
            body = await htmlToText(html);

        return read.Message with { Body = body[..Math.Min(body.Length, MaxBodyLength)], Truncated = body.Length > MaxBodyLength };
    }

    /// <summary>
    /// The message with both its bodies whole, or <see langword="null"/> for content its reader cannot read.
    /// </summary>
    public static EmailContent? ReadOrDefault(string fileName, byte[] content)
    {
        return ReadAs(fileName, content, ReadMsg, ReadEml);
    }

    /// <summary>
    /// The attachment of the number, from 1 in the order of <see cref="EmailPreview.Attachments"/>, or
    /// <see langword="null"/> where the message has none such or cannot be read.
    /// </summary>
    public static EmailAttachmentFile? ReadAttachmentOrDefault(string fileName, byte[] content, int number)
    {
        return ReadAs(
            fileName,
            content,
            mail => mail.Attachments.ElementAtOrDefault(number - 1) is { } attachment ? MsgAttachment(attachment) : null,
            mail => AttachedParts(mail).ElementAtOrDefault(number - 1) is { } part ? new EmailAttachmentFile(AttachmentName(part), EmlContent(part)) : null);
    }

    /// <summary>
    /// Every attachment in the order of <see cref="EmailPreview.Attachments"/>, one that only links a file without content, or
    /// <see langword="null"/> where the message cannot be read.
    /// </summary>
    public static IReadOnlyList<EmailAttachmentFile>? ReadAttachmentsOrDefault(string fileName, byte[] content)
    {
        return ReadAs(
            fileName,
            content,
            static mail => mail.Attachments.ConvertAll(static attachment => MsgAttachment(attachment) ?? new EmailAttachmentFile(UnnamedAttachment, [])),
            static mail => AttachedParts(mail).Select(static part => new EmailAttachmentFile(AttachmentName(part), EmlContent(part))).ToList());
    }

    // Each reader throws its own exceptions for a file it cannot read.
    private static T? ReadAs<T>(string fileName, byte[] content, Func<Storage.Message, T?> readMsg, Func<MimeMessage, T?> readEml)
        where T : class
    {
        // The charsets of older Czech mail, windows-1250 and iso-8859-2 among them, are code pages.
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);

        try
        {
            using var stream = new MemoryStream(content, writable: false);

            if (string.Equals(Path.GetExtension(fileName), ".msg", StringComparison.OrdinalIgnoreCase))
            {
                // The Outlook reader recurses into attached messages, whose storages nest in the one of the message.
                if (OleContainer.IsNestedPast(content, MaxMsgDepth))
                    return null;

                using var mail = new Storage.Message(stream);

                return readMsg(mail);
            }

            using var message = MimeMessage.Load(stream);

            return readEml(message);
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            return null;
        }
    }

    private static EmailContent ReadEml(MimeMessage mail)
    {
        var from = mail.From.Mailboxes.FirstOrDefault() is { } sender ? Address(sender.Name, sender.Address) : "";

        // A missing or unreadable Date header reads as the minimum.
        var date = mail.Date == DateTimeOffset.MinValue ? (DateTimeOffset?)null : mail.Date;

        var (text, html) = mail.Body is null ? new EmailText("", Html: null) : EmailText.Of(mail.Body);
        var shown = ShownContent(html);
        var attachments = AttachedParts(mail)
            .Select(part => new EmailAttachment(AttachmentName(part), AttachmentSize(part), IsShownPicture(shown, part.ContentId, AttachmentName(part), part.ContentType.MimeType)))
            .ToList();

        var message = new EmailPreview(
            from,
            [.. mail.To.Mailboxes.Select(static mailbox => Address(mailbox.Name, mailbox.Address))],
            [.. mail.Cc.Mailboxes.Select(static mailbox => Address(mailbox.Name, mailbox.Address))],
            mail.Subject ?? "",
            date,
            text ?? "",
            Truncated: false,
            attachments);

        return new EmailContent(message, html);
    }

    // Every part but the text and HTML of the message is an attachment, an inline picture included.
    private static IEnumerable<MimeEntity> AttachedParts(MimeMessage mail)
    {
        return mail.BodyParts.Where(static part => !EmailText.IsText(part));
    }

    // The identifiers of the parts the HTML refers to.
    private static HashSet<string> ShownContent(string? html)
    {
        return ContentReference.Matches(html ?? "")
            .Select(static match => Uri.UnescapeDataString(match.Groups["id"].Value))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
    }

    private static bool IsShownPicture(HashSet<string> shown, string? contentId, string name, string? mediaType)
    {
        return contentId is not null
            && shown.Contains(contentId.Trim('<', '>'))
            && (IsPicture(mediaType) || IsPicture(MimeTypes.GetMimeType(name)));
    }

    private static bool IsPicture(string? mediaType)
    {
        return mediaType?.StartsWith("image/", StringComparison.OrdinalIgnoreCase) == true;
    }

    private static string AttachmentName(MimeEntity part)
    {
        if (part is MimePart mimePart)
            return Named(mimePart.FileName);

        // An attached message is often named by its subject, or not at all.
        var name = FileNameRules.SafeFileName(part.ContentDisposition?.FileName ?? part.ContentType.Name ?? "", "zpráva");

        return name.EndsWith(".eml", StringComparison.OrdinalIgnoreCase) ? name : name + ".eml";
    }

    private static long AttachmentSize(MimeEntity part)
    {
        using var measure = new MeasuringStream();
        WriteContent(part, measure);

        return measure.Length;
    }

    private static byte[] EmlContent(MimeEntity part)
    {
        using var content = new MemoryStream();
        WriteContent(part, content);

        return content.ToArray();
    }

    private static void WriteContent(MimeEntity part, Stream target)
    {
        if (part is MimePart { Content: { } mimeContent })
            mimeContent.DecodeTo(target);
        else if (part is MessagePart { Message: { } attached })
            attached.WriteTo(target);
    }

    private static EmailContent ReadMsg(Storage.Message mail)
    {
        var html = mail.BodyHtml;
        var shown = ShownContent(html);

        var attachments = mail.Attachments.ConvertAll(attachment => attachment switch
        {
            Storage.Attachment file => new EmailAttachment(Named(file.FileName), file.Data?.Length ?? 0, IsShownPicture(shown, file.ContentId, Named(file.FileName), file.MimeType)),
            Storage.Message attached => new EmailAttachment(Named(attached.FileName), MsgContent(attached).Length, IsInline: false),
            _ => new EmailAttachment(UnnamedAttachment, 0, IsInline: false),
        });

        var message = new EmailPreview(
            Address(mail.Sender?.DisplayName, mail.Sender?.Email),
            Recipients(mail, RecipientType.To),
            Recipients(mail, RecipientType.Cc),
            mail.Subject ?? "",
            mail.ReceivedOn ?? mail.SentOn ?? mail.CreationTime,
            mail.BodyText ?? "",
            Truncated: false,
            attachments);

        return new EmailContent(message, html);
    }

    private static EmailAttachmentFile? MsgAttachment(object attachment)
    {
        // A linked file carries no content.
        if (attachment is Storage.Attachment file)
            return file.Data is { } data ? new EmailAttachmentFile(Named(file.FileName), data) : null;

        return attachment is Storage.Message attached ? new EmailAttachmentFile(Named(attached.FileName), MsgContent(attached)) : null;
    }

    private static byte[] MsgContent(Storage.Message attached)
    {
        using var content = new MemoryStream();
        attached.Save(content);

        return content.ToArray();
    }

    private static string Named(string? name)
    {
        return FileNameRules.SafeFileName(name ?? "", UnnamedAttachment);
    }

    // A recipient without a type is an addressee.
    private static List<string> Recipients(Storage.Message mail, RecipientType type)
    {
        return
        [
            .. mail.Recipients
                .Where(recipient => (recipient.Type ?? RecipientType.To) == type)
                .Select(static recipient => Address(recipient.DisplayName, recipient.Email)),
        ];
    }

    private static string Address(string? name, string? address)
    {
        if (!string.IsNullOrEmpty(name) && !string.IsNullOrEmpty(address) && !string.Equals(name, address, StringComparison.Ordinal))
            return $"{name} <{address}>";

        return !string.IsNullOrEmpty(address) ? address : name ?? "";
    }
}
