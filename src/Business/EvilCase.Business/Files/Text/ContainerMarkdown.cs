using EvilBrains.EvilCase.Domain.Files;
using EvilBrains.EvilCase.Formats;

namespace EvilBrains.EvilCase.Business.Files.Text;

/// <summary>
/// The envelope of a message and the list of files as Markdown. The files themselves have texts of their own.
/// </summary>
internal static class ContainerMarkdown
{
    private const string MomentFormat = "d. M. yyyy H:mm zzz";

    public static string OfDataMessage(DataMessage message)
    {
        (string Label, string Value)[] envelope =
        [
            (message.Kind == DataMessageKind.Message ? "Datová zpráva" : "Doručenka", message.MessageId),
            ("Věc", message.Subject),
            ("Odesílatel", Party(message.Sender)),
            ("Adresát", Party(message.Recipient)),
            ("K rukám", message.ToHands),
            ("Č. j. odesílatele", message.SenderRefNumber),
            ("Sp. zn. odesílatele", message.SenderIdent),
            ("Č. j. adresáta", message.RecipientRefNumber),
            ("Sp. zn. adresáta", message.RecipientIdent),
            ("Zmocnění", message.LegalTitle),
            ("Do vlastních rukou", message.PersonalDelivery ? "ano" : ""),
            ("Náhradní doručení", message.SubstituteDeliveryExcluded ? "vyloučeno" : ""),
            ("Dodáno", Moment(message.Delivered)),
            ("Doručeno", Moment(message.Accepted)),
        ];

        var events = message.Events.Select(static item => $"{Moment(item.Time)} {item.Description}".Trim());

        return string.Join('\n', [.. Fields(envelope), .. Nested("Přílohy", message.Attachments.Select(static file => file.Name)), .. Nested("Události", events)]);
    }

    public static string OfEmail(EmailContent email)
    {
        var message = email.Message;

        (string Label, string Value)[] headers =
        [
            ("Od", message.From),
            ("Komu", string.Join(", ", message.To)),
            ("Kopie", string.Join(", ", message.Cc)),
            ("Datum", Moment(message.Date)),
            ("Předmět", message.Subject),
        ];

        var attachments = message.Attachments
            .Where(static attachment => !attachment.IsInline)
            .Select(static attachment => attachment.Name);

        var head = string.Join('\n', [.. Fields(headers), .. Nested("Přílohy", attachments)]);

        return $"{head}\n\n{Body(email)}".Trim();
    }

    public static string OfFiles(IEnumerable<string> names)
    {
        return string.Join('\n', names.Select(static name => $"- {MarkdownText.Line(name)}"));
    }

    // Only the HTML body says where a picture stands in the text.
    private static string Body(EmailContent email)
    {
        var showsPictures = email.Message.Attachments.Any(static attachment => attachment.IsInline);

        var body = email.Html is { Length: > 0 } html && (showsPictures || string.IsNullOrWhiteSpace(email.Message.Body))
            ? HtmlText.Of(html)
            : email.Message.Body;

        var paragraphs = new List<string>();
        var lines = new List<string>();

        foreach (var line in body.ReplaceLineEndings("\n").Split('\n').Append(""))
        {
            if (!string.IsNullOrWhiteSpace(line))
            {
                lines.Add(line);
            }
            else if (lines.Count > 0)
            {
                paragraphs.Add(MarkdownText.Paragraph(string.Join('\n', lines)));
                lines.Clear();
            }
        }

        return string.Join("\n\n", paragraphs).Replace(HtmlText.PictureMark.ToString(), FileTextForm.Image, StringComparison.Ordinal);
    }

    private static IEnumerable<string> Fields(IEnumerable<(string Label, string Value)> fields)
    {
        return fields
            .Where(static field => !string.IsNullOrWhiteSpace(field.Value))
            .Select(static field => $"- {field.Label}: {MarkdownText.Line(field.Value)}");
    }

    private static IEnumerable<string> Nested(string label, IEnumerable<string> items)
    {
        var lines = items
            .Select(static item => $"  - {MarkdownText.Line(item)}")
            .ToList();

        return lines.Count == 0 ? [] : [$"- {label}:", .. lines];
    }

    private static string Party(DataMessageParty party)
    {
        var box = party.BoxId.Length == 0 ? "" : $"ID schránky {party.BoxId}";

        return string.Join(", ", new[] { party.Name, box, party.Address }.Where(static part => part.Length > 0));
    }

    // The offset the message carries: the server does not know the reader's time zone.
    private static string Moment(DateTimeOffset? moment)
    {
        return moment?.ToString(MomentFormat, CultureInfo.InvariantCulture) ?? "";
    }
}
