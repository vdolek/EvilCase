namespace EvilBrains.EvilCase.App.Files;

/// <summary>
/// A file the browser holds for a new act, under the number it holds it by.
/// </summary>
internal sealed record HeldFile(int Id, string Name, long Size);
