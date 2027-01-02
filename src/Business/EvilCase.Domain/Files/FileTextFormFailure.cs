using System.Text.Json.Serialization;
using EvilBrains.EvilCase.Domain.Json;

namespace EvilBrains.EvilCase.Domain.Files;

/// <summary>
/// What in a transcript breaks the form of <see cref="FileTextForm"/>.
/// </summary>
[JsonConverter(typeof(StrictJsonStringEnumConverter<FileTextFormFailure>))]
public enum FileTextFormFailure
{
    /// <summary>
    /// A character that is no Unicode text: U+0000 or a lone surrogate.
    /// </summary>
    InvalidCharacter = 0,

    FrontMatter = 1,

    /// <summary>
    /// The page markers do not name every page once, in order, from 1.
    /// </summary>
    PageMarkers = 2,
}
