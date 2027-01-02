namespace EvilBrains.EvilCase.Formats;

/// <summary>
/// The text of a shown sheet, cell by cell as Excel shows it.
/// </summary>
/// <param name="Name">The name on the sheet's tab.</param>
/// <param name="Rows">The shown rows with a text, each up to its last cell with one.</param>
/// <param name="UnreadRows">The rows after the last one read.</param>
public sealed record SheetText(string Name, IReadOnlyList<IReadOnlyList<string>> Rows, int UnreadRows);
