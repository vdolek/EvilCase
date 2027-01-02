namespace EvilBrains.EvilCase.Evals.Generator;

public class SampleSetTests
{
    [Test]
    public void EverySampleFitsOnItsPageWithNothingLeftToFill()
    {
        var pages = SampleSet
            .Documents(seed: 1)
            .Concat(SampleSet.InjectedDocuments().SelectMany(static document => new[] { SampleSet.Page(document, document.Injected, seed: 1), SampleSet.Page(document, document.Harmless, seed: 1) }))
            .ToList();

        using (Assert.EnterMultipleScope())
        {
            foreach (var page in pages)
            {
                Assert.That(page.Markdown, Does.Not.Contain('{'), page.Name);
                Assert.That(() => PageLayout.Of(page.Markdown), Throws.Nothing, page.Name);
            }
        }
    }

    [Test]
    public void TheSameSeedMakesTheSameDocumentAndAnotherOneOtherNumbers()
    {
        var first = SampleSet.Documents(seed: 1).ToList();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(SampleSet.Documents(seed: 1), Is.EqualTo(first));
            Assert.That(SampleSet.Documents(seed: 2).Intersect(first), Is.Empty);
        }
    }

    [TestCase(SamplePageForm.TextPdf, "application/pdf")]
    [TestCase(SamplePageForm.CleanScan, "image/jpeg")]
    [TestCase(SamplePageForm.ScannedPdf, "application/pdf")]
    [TestCase(SamplePageForm.SkewedScan, "image/jpeg")]
    [TestCase(SamplePageForm.Photo, "image/jpeg")]
    [TestCase(SamplePageForm.Fax, "image/png")]
    public void APageIsDrawnInEveryForm(SamplePageForm form, string mediaType)
    {
        var page = PageRenderer.Render(SampleSet.Documents(seed: 1).First(), form);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(page.MediaType, Is.EqualTo(mediaType));
            Assert.That(page.Data.Length, Is.GreaterThan(1000));
        }
    }
}
