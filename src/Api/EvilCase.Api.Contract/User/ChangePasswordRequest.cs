using System.ComponentModel.DataAnnotations;
using EvilBrains.EvilCase.Domain.Users;

namespace EvilBrains.EvilCase.Api.Contract.User;

public sealed record ChangePasswordRequest
{
    [Required]
    [StringLength(PasswordLimits.MaxLength)]
    public required string CurrentPassword { get; init; }

    [Required]
    [StringLength(PasswordLimits.MaxLength, MinimumLength = PasswordLimits.MinLength)]
    public required string NewPassword { get; init; }
}
