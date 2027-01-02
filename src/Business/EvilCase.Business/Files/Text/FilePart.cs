namespace EvilBrains.EvilCase.Business.Files.Text;

/// <summary>
/// A file inside another one: the number it has there, from 1, and the name it carries, with its folders in an archive.
/// </summary>
internal sealed record FilePart(int Number, string Name, long SizeBytes);
