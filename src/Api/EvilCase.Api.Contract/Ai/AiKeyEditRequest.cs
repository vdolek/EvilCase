using System.ComponentModel.DataAnnotations;

namespace EvilBrains.EvilCase.Api.Contract.Ai;

/// <summary>
/// The only place the whole key travels, towards the application. Not a record, whose <c>ToString</c> would show it.
/// </summary>
public sealed class AiKeyEditRequest
{
    /// <summary>
    /// Printable ASCII without a space: it travels in a header.
    /// </summary>
    [Required]
    [StringLength(AiLimits.MaxKeyLength, MinimumLength = AiLimits.MinKeyLength)]
    [RegularExpression("^[!-~]+$")]
    public required string ApiKey { get; init; }
}
