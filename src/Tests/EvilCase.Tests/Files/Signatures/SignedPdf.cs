using System.Text;

namespace EvilBrains.EvilCase.Tests.Files.Signatures;

/// <summary>
/// A one-page PDF with a signature field per revision, each signed over the file up to its revision as a PDF signer does.
/// </summary>
internal static class SignedPdf
{
    private const int ContentsCapacity = 8192;

    private const string ByteRangePlaceholder = "[0 0000000000 0000000000 0000000000]";

    /// <summary>
    /// The PDF with one revision per item of <paramref name="signers"/>, each adding a signature field whose value the item
    /// computes over the bytes it covers; with no signers, an unsigned PDF.
    /// </summary>
    public static byte[] Build(params Func<byte[], byte[]>[] signers)
    {
        return Build(widenGap: 0, signers);
    }

    /// <summary>
    /// The PDF of <see cref="Build(Func{byte[], byte[]}[])"/>, each byte range leaving out <paramref name="widenGap"/>
    /// bytes before the signature value as well.
    /// </summary>
    public static byte[] Build(int widenGap, params Func<byte[], byte[]>[] signers)
    {
        var pdf = new List<byte>("%PDF-1.7\n"u8.ToArray());
        long? previousXref = null;
        var size = 4;

        var objects = new SortedDictionary<int, string>
        {
            [2] = "<</Type/Pages/Kids[3 0 R]/Count 1>>",
            [3] = "<</Type/Page/Parent 2 0 R/MediaBox[0 0 595 842]>>",
        };

        var fields = new List<string>();
        if (signers.Length == 0)
        {
            objects[1] = "<</Type/Catalog/Pages 2 0 R>>";
            Revision(pdf, objects, ref previousXref, size);
        }

        foreach (var sign in signers)
        {
            var field = size;
            size += 2;
            fields.Add(string.Create(CultureInfo.InvariantCulture, $"{field} 0 R"));

            objects[1] = $"<</Type/Catalog/Pages 2 0 R/AcroForm<</Fields[{string.Join(' ', fields)}]/SigFlags 3>>>>";
            objects[field] = string.Create(CultureInfo.InvariantCulture, $"<</FT/Sig/T(Podpis {field})/V {field + 1} 0 R>>");
            objects[field + 1] = $"<</Type/Sig/Filter/Adobe.PPKLite/SubFilter/adbe.pkcs7.detached/ByteRange{ByteRangePlaceholder}/Contents<{new string('0', 2 * ContentsCapacity)}>>>";

            var revisionStart = pdf.Count;
            Revision(pdf, objects, ref previousXref, size);
            objects.Clear();

            SignLast(pdf, revisionStart, widenGap, sign);
        }

        return [.. pdf];
    }

    private static void Revision(List<byte> pdf, SortedDictionary<int, string> objects, ref long? previousXref, int size)
    {
        var offsets = new List<(int Number, int Offset)>();
        foreach (var (number, body) in objects)
        {
            offsets.Add((number, pdf.Count));
            pdf.AddRange(Encoding.ASCII.GetBytes(string.Create(CultureInfo.InvariantCulture, $"{number} 0 obj\n{body}\nendobj\n")));
        }

        var xref = pdf.Count;
        var table = new StringBuilder("xref\n");
        if (previousXref is null)
            table.Append("0 1\n0000000000 65535 f \n");

        foreach (var (number, offset) in offsets)
            table.Append(CultureInfo.InvariantCulture, $"{number} 1\n{offset:D10} 00000 n \n");

        var prev = previousXref is { } previous ? string.Create(CultureInfo.InvariantCulture, $"/Prev {previous}") : "";
        table.Append(CultureInfo.InvariantCulture, $"trailer\n<</Size {size}/Root 1 0 R{prev}>>\nstartxref\n{xref}\n%%EOF\n");
        pdf.AddRange(Encoding.ASCII.GetBytes(table.ToString()));

        previousXref = xref;
    }

    private static void SignLast(List<byte> pdf, int revisionStart, int widenGap, Func<byte[], byte[]> sign)
    {
        var bytes = pdf.ToArray();
        var revision = Encoding.Latin1.GetString(bytes, revisionStart, bytes.Length - revisionStart);

        var rangeAt = revisionStart + revision.IndexOf(ByteRangePlaceholder, StringComparison.Ordinal);
        var valueStart = revisionStart + revision.IndexOf("/Contents<", StringComparison.Ordinal) + "/Contents".Length;
        var gapStart = valueStart - widenGap;
        var gapEnd = valueStart + (2 * ContentsCapacity) + 2;
        var tail = bytes.Length - gapEnd;

        Encoding.ASCII.GetBytes(string.Create(CultureInfo.InvariantCulture, $"[0 {gapStart:D10} {gapEnd:D10} {tail:D10}]")).CopyTo(bytes, rangeAt);

        var signature = sign([.. bytes.AsSpan(0, gapStart), .. bytes.AsSpan(gapEnd)]);
        Encoding.ASCII.GetBytes(Convert.ToHexString(signature)).CopyTo(bytes, valueStart + 1);

        pdf.Clear();
        pdf.AddRange(bytes);
    }
}
