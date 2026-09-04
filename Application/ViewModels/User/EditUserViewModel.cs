using System.ComponentModel.DataAnnotations;
using Domain.Enums;

namespace Application.ViewModels.User;

public class EditUserViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "El nombre es obligatorio.")]
    [Display(Name = "Nombre")]
    public string FirstName { get; set; } = string.Empty;

    [Required(ErrorMessage = "El apellido es obligatorio.")]
    [Display(Name = "Apellido")]
    public string LastName { get; set; } = string.Empty;

    [Required(ErrorMessage = "El correo electrónico es obligatorio.")]
    [EmailAddress(ErrorMessage = "El correo electrónico no es válido.")]
    [Display(Name = "Correo Electrónico")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "El nombre de usuario es obligatorio.")]
    [Display(Name = "Usuario")]
    public string Username { get; set; } = string.Empty;

    [DataType(DataType.Password)]
    [Display(Name = "Nueva Contraseña (Opcional)")]
    public string? Password { get; set; }
    
    [DataType(DataType.Password)]
    [Display(Name = "Confirmar contraseña (Opcional)")]
    public string? ConfirmPassword { get; set; }

    [Required(ErrorMessage = "El rol es obligatorio.")]
    [Display(Name = "Rol")]
    public UserRole Role { get; set; }

    [Display(Name = "Partido Político")]
    public int? PoliticalPartyId { get; set; }

    [Display(Name = "Estado Activo")]
    public bool IsActive { get; set; }

    public System.Collections.Generic.List<Application.ViewModels.PoliticalParty.PoliticalPartyViewModel> AvailableParties { get; set; } = new();
}
