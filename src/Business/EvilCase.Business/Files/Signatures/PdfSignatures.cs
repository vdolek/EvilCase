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

    private static FileSignersResponse Signers(byte[] pdf, Func<byte[], byte[], FileSignersResponse> read)
    {
        var signatures = Read(pdf);
        if (signatures.Count > FileLimits.MaxSigners)
            return new FileSignersResponse { Problem = FileSignersProblem.TooManySigners, Signers = [] };

        var signers = new List<FileSigner>();
        foreach (var signature in signatures)
        {
            var split = Split(pdf, signature.ByteRange);

            var response = split is { } parts ? read(parts.Cms, parts.Covered) : Mismatched(CmsSigners.Read(signature.Contents));

            if (response.Problem is not null)
                return response;

            var changedAfterSigning = split is not null && signature.ByteRange[2] + signature.ByteRange[3] < pdf.Length;

            signers.AddRange(response.Signers.Select(signer => signer with { ChangedAfterSigning = changedAfterSigning }));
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
