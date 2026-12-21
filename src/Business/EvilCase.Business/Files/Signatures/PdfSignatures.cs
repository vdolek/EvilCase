using System.Text;
using EvilBrains.EvilCase.Api.Contract.Files;
using UglyToad.PdfPig;
using UglyToad.PdfPig.AcroForms.Fields;
using UglyToad.PdfPig.Tokens;

namespace EvilBrains.EvilCase.Business.Files.Signatures;

/// <summary>
/// The signatures a PDF carries in its signature fields: a detached CMS over the bytes its byte range names.
/// </summary>
internal static class PdfSignatures
{
    /// <summary>
    /// The subfilters of a detached CMS signature; others (a document timestamp, the legacy formats) are not read.
    /// </summary>
    private static readonly NameToken ByteRange = NameToken.Create("ByteRange");

    private static readonly string[] DetachedSubFilters = ["adbe.pkcs7.detached", "ETSI.CAdES.detached"];

    public static bool IsPdf(ReadOnlySpan<byte> content)
    {
        return content.StartsWith("%PDF-"u8);
    }

    /// <summary>
    /// The signers of every signature of <paramref name="pdf"/>, as the signatures state them.
    /// </summary>
    public static FileSignersResponse List(byte[] pdf)
    {
        return Signers(pdf, static (cms, _) => CmsSigners.Read(cms));
    }

    /// <summary>
    /// The signers of every signature of <paramref name="pdf"/> with their verdicts over the bytes each signature covers.
    /// </summary>
    public static FileSignersResponse Verify(byte[] pdf, SignatureTrust trust, ISignatureRevocation revocation, DateTime now)
    {
        return Signers(pdf, (cms, covered) => SignedFileSignature.Verify(cms, covered, trust, revocation, now));
    }

    /// <summary>
    /// The length of the earlier revision the signature numbered <paramref name="number"/> covers, numbered from 1 as the listing
    /// numbers them; null where that signature does not exist or covers no earlier revision. The revision is the file's start.
    /// </summary>
    public static long? SignedRevisionLength(byte[] pdf, int number)
    {
        var signatures = Read(pdf);
        if (signatures.Count > FileLimits.MaxSigners || number < 1 || number > signatures.Count)
            return null;

        var byteRange = signatures[number - 1].ByteRange;

        return Split(pdf, byteRange) is null ? null : EarlierRevisionLength(pdf, byteRange);
    }

    private static FileSignersResponse Signers(byte[] pdf, Func<byte[], byte[], FileSignersResponse> read)
    {
        var signatures = Read(pdf);
        if (signatures.Count > FileLimits.MaxSigners)
            return new FileSignersResponse { Problem = FileSignersProblem.TooManySigners, Signers = [] };

        var signers = new List<FileSigner>();
        foreach (var (index, signature) in signatures.Index())
        {
            var split = Split(pdf, signature.ByteRange);

            var response = split is { } parts ? read(parts.Cms, parts.Covered) : Mismatched(CmsSigners.Read(signature.Contents));

            if (response.Problem is not null)
                return response;

            int? signedRevision = split is not null && EarlierRevisionLength(pdf, signature.ByteRange) is not null ? index + 1 : null;

            signers.AddRange(response.Signers.Select(signer => signer with { ChangedAfterSigning = signedRevision is not null, SignedRevision = signedRevision }));
        }

        return signers.Count > FileLimits.MaxSigners
            ? new FileSignersResponse { Problem = FileSignersProblem.TooManySigners, Signers = [] }
            : new FileSignersResponse { Signers = signers };
    }

    /// <summary>
    /// The listed signers, each invalid: the byte range does not name what the signature covers.
    /// </summary>
    private static FileSignersResponse Mismatched(FileSignersResponse listed)
    {
        if (listed.Problem is not null)
            return listed;

        return listed with
        {
            Signers = [.. listed.Signers.Select(static signer => signer with { State = FileSignatureState.Invalid, Problem = FileSignerProblem.ContentMismatch })],
        };
    }

    /// <summary>
    /// The signature value in the gap of the byte range and the bytes it covers: the file from its start without the gap,
    /// which holds only the value's hex string; null for any other byte range.
    /// </summary>
    private static (byte[] Cms, byte[] Covered)? Split(byte[] pdf, long[] byteRange)
    {
        if (byteRange is not [0, var gapStart and > 0, var gapEnd, var tail and >= 0] || gapEnd - gapStart < 2 || gapEnd > pdf.Length - tail)
            return null;

        if (pdf[gapStart] != '<' || pdf[gapEnd - 1] != '>')
            return null;

        // Read from the file, not the parsed string: an encrypted PDF leaves the signature value unencrypted.
        byte[] cms;
        try
        {
            cms = Convert.FromHexString(Encoding.ASCII.GetString(pdf, (int)gapStart + 1, (int)(gapEnd - gapStart - 2)));
        }
        catch (FormatException)
        {
            return null;
        }

        return (cms, [.. pdf.AsSpan(0, (int)gapStart), .. pdf.AsSpan((int)gapEnd, (int)tail)]);
    }

    /// <summary>
    /// The end of the bytes a byte range that passed <see cref="Split"/> covers, where it comes before the file's end; null where
    /// the signature covers the file to its end.
    /// </summary>
    private static long? EarlierRevisionLength(byte[] pdf, long[] byteRange)
    {
        var end = byteRange[2] + byteRange[3];

        return end < pdf.Length ? end : null;
    }

    /// <summary>
    /// The detached CMS signatures of the signature fields; none where the file does not open as a PDF.
    /// </summary>
    private static List<PdfSignature> Read(byte[] pdf)
    {
        try
        {
            using var document = PdfDocument.Open(pdf);
            if (!document.TryGetForm(out var form))
                return [];

            var scanner = document.Structure.TokenScanner;
            var signatures = new List<PdfSignature>();

            foreach (var field in Terminal(form.Fields).OfType<AcroSignatureField>())
            {
                if (!field.Dictionary.TryGet(NameToken.V, scanner, out DictionaryToken? value)
                    || !value.TryGet(NameToken.SubFilter, scanner, out NameToken? subFilter)
                    || !DetachedSubFilters.Contains(subFilter.Data, StringComparer.Ordinal)
                    || !value.TryGet(NameToken.Contents, scanner, out HexToken? contents)
                    || !value.TryGet(ByteRange, scanner, out ArrayToken? byteRange))
                {
                    continue;
                }

                long[] range = [.. byteRange.Data.Select(static item => item is NumericToken { HasDecimalPlaces: false } number ? number.Long : -1)];

                signatures.Add(new PdfSignature([.. contents.Bytes], range));
            }

            return signatures;
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            // PdfPig reports malformed input through assorted exception types.
            return [];
        }
    }

    private static IEnumerable<AcroFieldBase> Terminal(IEnumerable<AcroFieldBase> fields)
    {
        return fields.SelectMany(static field => field is AcroNonTerminalField parent ? Terminal(parent.Children) : [field]);
    }

    /// <summary>
    /// One signature value as parsed with the byte range it names; a range entry that is no whole number reads as -1.
    /// </summary>
    private sealed record PdfSignature(byte[] Contents, long[] ByteRange);
}
