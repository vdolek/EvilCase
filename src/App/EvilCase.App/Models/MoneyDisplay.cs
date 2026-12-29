namespace EvilBrains.EvilCase.App.Models;

internal static class MoneyDisplay
{
    private const decimal Cent = 0.01m;

    private static readonly NumberFormatInfo Czech = NumberFormatInfo.ReadOnly(
        new NumberFormatInfo { NumberGroupSeparator = "\u00A0", NumberDecimalSeparator = "," });

    /// <summary>
    /// An amount on cents: "1 234,50". Less than half a cent is "&lt; 0,01", so it never reads as nothing.
    /// </summary>
    public static string Text(decimal amount)
    {
        return amount is > 0 and < Cent / 2 ? "< 0,01" : amount.ToString("N2", Czech);
    }

    /// <summary>
    /// An amount as a person writes it, with a comma or a dot and with spaces between thousands.
    /// </summary>
    public static decimal? Parse(string text)
    {
        var digits = string.Concat(text.Where(static character => !char.IsWhiteSpace(character))).Replace(',', '.');

        return decimal.TryParse(digits, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var amount) ? amount : null;
    }
}
