using EvilBrains.EvilCase.Api.Contract.Files;
using EvilBrains.EvilCase.Business.Files.Signatures;

namespace EvilBrains.EvilCase.Tests.Files.Signatures;

public class PdfSignaturesTests
{
    private const string QualifiedSignaturePolicy = "0.4.0.194112.1.2";

    private static readonly DateTime Now = new(2026, 10, 27, 9, 0, 0, DateTimeKind.Utc);

    private static readonly DateTimeOffset YearStart = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    private static readonly DateTimeOffset YearEnd = new(2027, 1, 1, 0, 0, 0, TimeSpan.Zero);

    private TestPki pki = null!;

    [SetUp]
    public void SetUpPki()
    {
        this.pki = TestPki.Create();
    }

    [TearDown]
    public void TearDownPki()
    {
        this.pki.Dispose();
    }

    [Test]
    public void ASignedPdfIsValidOverTheBytesItsByteRangeCovers()
    {
        var pdf = SignedPdf.Build(this.Sign("Jan Testovací"));

        var signer = this.Verify(pdf).Signers.Single();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(signer.State, Is.EqualTo(FileSignatureState.Valid));
            Assert.That(signer.Timestamped, Is.EqualTo(SignedFile.Timestamped.UtcDateTime));
            Assert.That(signer.ChangedAfterSigning, Is.False);
        }
    }

    [Test]
    public void AByteChangedInTheCoveredRangeMakesThePdfSignatureInvalid()
    {
        var pdf = SignedPdf.Build(this.Sign("Jan Testovací"));
        var page = pdf.AsSpan().IndexOf("595 842"u8);
        pdf[page] = (byte)'6';

        var signer = this.Verify(pdf).Signers.Single();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(signer.State, Is.EqualTo(FileSignatureState.Invalid));
            Assert.That(signer.Problem, Is.EqualTo(FileSignerProblem.ContentMismatch));
        }
    }

    [Test]
    public void AByteRangeLeavingOutMoreThanTheSignatureValueIsInvalid()
    {
        var pdf = SignedPdf.Build(widenGap: 1, this.Sign("Jan Testovací"));

        var signer = this.Verify(pdf).Signers.Single();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(signer.State, Is.EqualTo(FileSignatureState.Invalid), "a byte outside the signature value is never left uncovered");
            Assert.That(signer.Problem, Is.EqualTo(FileSignerProblem.ContentMismatch));
        }
    }

    [Test]
    public void ASignatureCarryingItsOwnContentIsVerifiedOverTheCoveredBytes()
    {
        var certificate = this.pki.IssueSeal(YearStart, YearEnd, commonName: "Jan Testovací", policy: QualifiedSignaturePolicy);
        var pdf = SignedPdf.Build(_ => SignedFile.Sign("%PDF-1.7 jiný dokument"u8.ToArray(), detached: false, [certificate]));

        var signer = this.Verify(pdf).Signers.Single();

        Assert.That(signer.State, Is.EqualTo(FileSignatureState.Invalid), "the content a signature carries never stands in for the bytes of the PDF");
    }

    [Test]
    public void AnUnsignedPdfHasNoSigners()
    {
        var response = this.Verify(SignedPdf.Build());

        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.Problem, Is.Null);
            Assert.That(response.Signers, Is.Empty);
        }
    }

    [Test]
    public void EachRevisionsSignatureIsVerifiedAndAnEarlierOneNotesTheLaterChanges()
    {
        var pdf = SignedPdf.Build(this.Sign("Jan Testovací"), this.Sign("Eva Testovací"));

        var signers = this.Verify(pdf).Signers;

        Assert.That(
            signers.Select(static signer => (signer.Name, signer.State, signer.ChangedAfterSigning, signer.SignedRevision)),
            Is.EqualTo(new (string, FileSignatureState?, bool, int?)[] { ("Jan Testovací", FileSignatureState.Valid, true, 1), ("Eva Testovací", FileSignatureState.Valid, false, null) }),
            "a signature over an earlier revision stays valid, notes the content added after it and numbers the revision it signed");
    }

    [Test]
    public void TheRevisionAnEarlierSignatureCoversIsThePdfItSigned()
    {
        var pdf = SignedPdf.Build(this.Sign("Jan Testovací"), this.Sign("Eva Testovací"));

        var revision = pdf[..(int)PdfSignatures.SignedRevisionLength(pdf, 1)!.Value];

        using (Assert.EnterMultipleScope())
        {
            Assert.That(
                this.Verify(revision).Signers.Select(static signer => (signer.Name, signer.State, signer.ChangedAfterSigning)),
                Is.EqualTo(new (string, FileSignatureState?, bool)[] { ("Jan Testovací", FileSignatureState.Valid, false) }),
                "the signed revision is a PDF its signature covers to the end, without the later signature");
            Assert.That(PdfSignatures.SignedRevisionLength(pdf, 2), Is.Null, "the last signature covers the whole file, which is no earlier revision");
        }
    }

    [Test]
    public void NoRevisionIsNamedWhereTheByteRangeFailsItsCheckOrNoSignatureHasTheNumber()
    {
        var widened = SignedPdf.Build(widenGap: 1, Dummy, Dummy);
        var pdf = SignedPdf.Build(Dummy, Dummy);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(PdfSignatures.SignedRevisionLength(widened, 1), Is.Null, "a byte range leaving out more than the signature value names no revision");
            Assert.That(PdfSignatures.SignedRevisionLength(pdf, 1), Is.Not.Null);
            Assert.That(PdfSignatures.SignedRevisionLength(pdf, 0), Is.Null, "a number no signature carries names no revision");
            Assert.That(PdfSignatures.SignedRevisionLength(pdf, 3), Is.Null, "a number no signature carries names no revision");
        }
    }

    [Test]
    public void TheListingReadsTheSignersWithoutVerdicts()
    {
        var pdf = SignedPdf.Build(this.Sign("Jan Testovací"));

        var signer = PdfSignatures.List(pdf).Signers.Single();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(signer.Name, Is.EqualTo("Jan Testovací"));
            Assert.That(signer.State, Is.Null);
        }
    }

    private static byte[] Dummy(byte[] covered)
    {
        return [0x30];
    }

    private Func<byte[], byte[]> Sign(string commonName)
    {
        var certificate = this.pki.IssueSeal(YearStart, YearEnd, commonName: commonName, policy: QualifiedSignaturePolicy);
        var tsa = this.pki.IssueTsa();

        return covered => SignedFile.Sign(covered, detached: true, [certificate], tsa);
    }

    private FileSignersResponse Verify(byte[] pdf)
    {
        return PdfSignatures.Verify(pdf, this.pki.Trust, new StubSignatureRevocation(SignatureRevocationStatus.NotRevoked), Now);
    }
}
