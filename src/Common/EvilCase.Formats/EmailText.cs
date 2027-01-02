using System.Net;
using MimeKit;

namespace EvilBrains.EvilCase.Formats;

/// <summary>
/// The text of a MIME message from every part that carries it: a mail client writes the text behind a file placed inside
/// the message as another part. Null where a part is only in the other form.
/// </summary>
internal sealed record EmailText(string? Plain, string? Html)
{
    public static bool IsText(MimeEntity part)
    {
        return !part.IsAttachment && part is TextPart { IsPlain: true } or TextPart { IsHtml: true };
    }

    public static EmailText Of(MimeEntity entity)
    {
        return entity switch
        {
            MultipartAlternative alternatives => OfAlternatives(alternatives.Select(Of)),
            Multipart multipart => OfSequence(multipart.Select(Of)),
            TextPart { IsHtml: true } text when IsText(text) => new EmailText(Plain: null, text.Text),
            TextPart text when IsText(text) => new EmailText(text.Text, Html: null),
            _ => new EmailText(Plain: null, Html: null),
        };
    }

    // The same text in several forms, the richest last.
    private static EmailText OfAlternatives(IEnumerable<EmailText> parts)
    {
        var texts = parts.ToList();

        return new EmailText(
            texts.Select(static text => text.Plain).FirstOrDefault(static text => text is not null),
            texts.Select(static text => text.Html).LastOrDefault(static html => html is not null));
    }

    private static EmailText OfSequence(IEnumerable<EmailText> parts)
    {
        var texts = parts
            .Where(static text => text.Plain is not null || text.Html is not null)
            .ToList();

        return texts switch
        {
            [] => new EmailText(Plain: null, Html: null),
            [var only] => only,
            _ => new EmailText(
                texts.TrueForAll(static text => text.Plain is not null) ? string.Join("\n\n", texts.Select(static text => text.Plain)) : null,
                texts.Exists(static text => text.Html is not null) ? string.Join('\n', texts.Select(static text => text.Html ?? $"<pre>{WebUtility.HtmlEncode(text.Plain)}</pre>")) : null),
        };
    }
}
