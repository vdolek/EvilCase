using System.Text;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;
using EvilBrains.EvilCase.Api.Contract.Files;

namespace EvilBrains.EvilCase.App.Files;

/// <summary>
/// Reads an ISDS data message or delivery receipt from its ZFO: a CMS SignedData whose content is the ISDS XML.
/// The signature is not verified. Elements match by local name, so every ISDS namespace version reads.
/// </summary>
internal static partial class DataMessageZfo
{
    public const long MaxBytes = FileLimits.MaxDataMessageBytes;

    // Deeper than any ISDS message; loading XML slows quadratically with its nesting.
    private const int MaxXmlDepth = 100;

    private static readonly XmlReaderSettings XmlSettings = new()
    {
        DtdProcessing = DtdProcessing.Prohibit,
        XmlResolver = null,
        IgnoreComments = true,
        IgnoreProcessingInstructions = true,
    };

    /// <summary>
    /// The message or receipt, or <see langword="null"/> for anything else, a Software602 form included.
    /// </summary>
    public static DataMessage? ParseOrDefault(byte[] zfo)
    {
        try
        {
            return SignedData.ParseOrDefault(zfo)?.Content is { } xml ? Read(xml) : null;
        }
        catch (Exception exception) when (exception is XmlException or FormatException)
        {
            return null;
        }
    }

    private static DataMessage? Read(byte[] xml)
    {
        using (var scan = XmlReader.Create(new MemoryStream(xml, writable: false), XmlSettings))
        {
            while (scan.Read())
            {
                if (scan.Depth > MaxXmlDepth)
                    return null;
            }
        }

        using var stream = new MemoryStream(xml, writable: false);
        using var reader = XmlReader.Create(stream, XmlSettings);
        var root = XDocument.Load(reader).Root!;
        var envelope = root.DescendantsAndSelf().FirstOrDefault(static element => element.Name.LocalName is "dmReturnedMessage" or "dmDelivery");
        if (envelope is null || Child(envelope, "dmDm") is not { } dm)
            return null;

        var receipt = string.Equals(envelope.Name.LocalName, "dmDelivery", StringComparison.Ordinal);

        return new DataMessage(
            receipt ? DataMessageKind.Receipt : DataMessageKind.Message,
            Text(dm, "dmAnnotation"),
            new DataMessageParty(Text(dm, "dmSender"), Text(dm, "dbIDSender"), Text(dm, "dmSenderAddress")),
            new DataMessageParty(Text(dm, "dmRecipient"), Text(dm, "dbIDRecipient"), Text(dm, "dmRecipientAddress")),
            Text(dm, "dmSenderRefNumber"),
            Text(dm, "dmSenderIdent"),
            Text(dm, "dmRecipientRefNumber"),
            Text(dm, "dmRecipientIdent"),
            Text(dm, "dmToHands"),
            LegalTitle(dm),
            Flag(dm, "dmPersonalDelivery") == true,
            Flag(dm, "dmAllowSubstDelivery") == false && FromPublicAuthority(envelope, dm),
            Text(dm, "dmID"),
            Moment(envelope, "dmDeliveryTime"),
            Moment(envelope, "dmAcceptanceTime"),
            receipt ? [] : ReadAttachments(dm),
            receipt ? ReadEvents(envelope) : []);
    }

    private static List<DataMessageAttachment> ReadAttachments(XElement dm)
    {
        var attachments = new List<DataMessageAttachment>();
        foreach (var file in Children(dm, "dmFiles").SelectMany(static files => Children(files, "dmFile")))
        {
            // ISDS carries the description as an attribute; an element of the name reads too.
            var description = Attribute(file, "dmFileDescr") ?? Text(file, "dmFileDescr");
            var name = SafeFileName(description);
            var main = string.Equals(Attribute(file, "dmFileMetaType"), "main", StringComparison.Ordinal);
            if (Child(file, "dmEncodedContent") is { } encoded)
                attachments.Add(new DataMessageAttachment(name, Convert.FromBase64String(encoded.Value), main));
            else if (Child(file, "dmXMLContent")?.Elements().FirstOrDefault() is { } content)
                attachments.Add(new DataMessageAttachment(name, Encoding.UTF8.GetBytes(content.ToString()), main));
        }

        return attachments;
    }

    private static List<DataMessageEvent> ReadEvents(XElement delivery)
    {
        return
        [
            .. Children(delivery, "dmEvents")
                .SelectMany(static events => Children(events, "dmEvent"))
                .Select(static item => new DataMessageEvent(Moment(item, "dmEventTime"), EventCode.Replace(Text(item, "dmEventDescr"), ""))),
        ];
    }

    // "zákon č. 500/2004 Sb., § 19 odst. 4 písm. a" from the filled parts; empty when no part is filled.
    private static string LegalTitle(XElement dm)
    {
        var (law, year) = (Text(dm, "dmLegalTitleLaw"), Text(dm, "dmLegalTitleYear"));
        var act = law.Length == 0 ? "" : $"zákon č. {law}";
        if (act.Length > 0 && year.Length > 0)
            act += $"/{year} Sb.";

        string[] provision = [Marked("§", Text(dm, "dmLegalTitleSect")), Marked("odst.", Text(dm, "dmLegalTitlePar")), Marked("písm.", Text(dm, "dmLegalTitlePoint"))];

        return string.Join(", ", new[] { act, string.Join(' ', provision.Where(static part => part.Length > 0)) }.Where(static part => part.Length > 0));

        static string Marked(string mark, string value)
        {
            return value.Length == 0 ? "" : $"{mark} {value}";
        }
    }

    // A message a public authority sent: type V, or no type given. Only such a sender can exclude substitute delivery.
    private static bool FromPublicAuthority(XElement envelope, XElement dm)
    {
        return ((string?)envelope.Attribute("dmType") ?? (string?)dm.Attribute("dmType")) is null or "V";
    }

    private static bool? Flag(XElement parent, string localName)
    {
        return Text(parent, localName) switch
        {
            "true" or "1" => true,
            "false" or "0" => false,
            _ => null,
        };
    }

    // The name the attachment is shown and saved under: its last path segment, safe to save.
    private static string SafeFileName(string description)
    {
        return FileNameRules.SafeFileName(FileNameRules.LastSegment(description), "příloha");
    }

    private static IEnumerable<XElement> Children(XElement parent, string localName)
    {
        return parent.Elements().Where(element => string.Equals(element.Name.LocalName, localName, StringComparison.Ordinal));
    }

    private static string? Attribute(XElement element, string localName)
    {
        return element.Attributes().FirstOrDefault(attribute => string.Equals(attribute.Name.LocalName, localName, StringComparison.Ordinal))?.Value;
    }

    private static XElement? Child(XElement parent, string localName)
    {
        return Children(parent, localName).FirstOrDefault();
    }

    private static string Text(XElement parent, string localName)
    {
        return Child(parent, localName)?.Value.Trim() ?? "";
    }

    private static DateTimeOffset? Moment(XElement parent, string localName)
    {
        return DateTimeOffset.TryParse(Text(parent, localName), CultureInfo.InvariantCulture, DateTimeStyles.None, out var moment) ? moment : null;
    }

    [GeneratedRegex(@"^EV\d+:\s*", RegexOptions.None, matchTimeoutMilliseconds: 1000)]
    private static partial Regex EventCode { get; }
}
