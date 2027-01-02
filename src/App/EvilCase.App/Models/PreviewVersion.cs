using EvilBrains.EvilCase.Api.Contract.Files;
using EvilBrains.EvilCase.Domain.Files;

namespace EvilBrains.EvilCase.App.Models;

/// <summary>
/// A version the preview of a file works with: of the file itself or, where it has a source, of its transcript.
/// </summary>
public sealed record PreviewVersion
{
    public required int Number { get; init; }

    /// <summary>
    /// The bytes of a file, the characters of a transcript.
    /// </summary>
    public required long Size { get; init; }

    public required DateTime Created { get; init; }

    /// <summary>
    /// Who made it; of a transcript by a model the name of the model.
    /// </summary>
    public required string Author { get; init; }

    public FileTextSource? Source { get; init; }

    public static PreviewVersion Of(FileVersionItem version)
    {
        return new PreviewVersion { Number = version.Number, Size = version.SizeBytes, Created = version.Created, Author = version.UploaderEmail };
    }

    public static PreviewVersion Of(FileTextVersionItem version)
    {
        return new PreviewVersion
        {
            Number = version.Number,
            Size = version.Length,
            Created = version.Created,
            Author = version.Model ?? version.AuthorEmail,
            Source = version.Source,
        };
    }

    /// <summary>
    /// Why the version does not compare by its content; <paramref name="notUtf8"/> is what its read found.
    /// </summary>
    public string? CompareProblem(bool notUtf8)
    {
        if (this.Source is null)
            return FileTypeDisplay.CompareProblem(this.Number, this.Size, notUtf8);

        return this.Size > FileTypeDisplay.MaxTextBytes ? string.Create(CultureInfo.InvariantCulture, $"Verzi {this.Number} nelze porovnat: přepis je příliš dlouhý") : null;
    }
}
