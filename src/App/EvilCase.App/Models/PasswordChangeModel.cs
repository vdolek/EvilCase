using System.ComponentModel.DataAnnotations;
using EvilBrains.EvilCase.Domain.Users;

namespace EvilBrains.EvilCase.App.Models;

internal sealed class PasswordChangeModel
{
    [Required(ErrorMessage = "Zadejte současné heslo")]
    public string CurrentPassword { get; set; } = "";

    [Required(ErrorMessage = "Zadejte nové heslo")]
    [MinLength(PasswordLimits.MinLength, ErrorMessage = "Nové heslo musí mít alespoň 12 znaků.")]
    [MaxLength(PasswordLimits.MaxLength, ErrorMessage = "Nové heslo může mít nejvýše 128 znaků.")]
    public string NewPassword { get; set; } = "";

    [Required(ErrorMessage = "Zadejte nové heslo znovu")]
    [Compare(nameof(NewPassword), ErrorMessage = "Nová hesla se neshodují.")]
    public string NewPasswordAgain { get; set; } = "";
}
