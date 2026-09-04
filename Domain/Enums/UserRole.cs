using System.ComponentModel.DataAnnotations;

namespace Domain.Enums;

public enum UserRole
{
    [Display(Name = "Administrador")]
    Admin,
    [Display(Name = "Dirigente")]
    Leader
}