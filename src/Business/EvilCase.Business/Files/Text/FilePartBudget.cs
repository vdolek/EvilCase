namespace EvilBrains.EvilCase.Business.Files.Text;

/// <summary>
/// How many parts a file version may still get and how many bytes they may unpack to together.
/// </summary>
internal sealed record FilePartBudget(int Count, long SizeBytes);
