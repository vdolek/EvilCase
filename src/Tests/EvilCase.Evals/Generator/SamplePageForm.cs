namespace EvilBrains.EvilCase.Evals.Generator;

/// <summary>
/// How a page reaches the model.
/// </summary>
public enum SamplePageForm
{
    /// <summary>
    /// A one-page PDF with letters.
    /// </summary>
    TextPdf,

    CleanScan,

    /// <summary>
    /// A clean scan lying on its side in a PDF that turns the page upright.
    /// </summary>
    ScannedPdf,

    SkewedScan,

    Photo,

    /// <summary>
    /// 100 dpi, black and white only.
    /// </summary>
    Fax,
}
