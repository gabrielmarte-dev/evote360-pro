using System.ComponentModel.DataAnnotations;

namespace Application.ViewModels.Citizen;

public class EditCitizenViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "El nombre es obligatorio.")]
    [Display(Name = "Nombre")]
    public string FirstName { get; set; } = string.Empty;

    [Required(ErrorMessage = "El apellido es obligatorio.")]
    [Display(Name = "Apellido")]
    public string LastName { get; set; } = string.Empty;

    [Required(ErrorMessage = "El correo electrónico es obligatorio.")]
    [EmailAddress(ErrorMessage = "El formato del correo electrónico no es válido.")]
    [Display(Name = "Correo Electrónico")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "El documento de identidad es obligatorio.")]
    [Display(Name = "Documento de Identidad")]
    public string IdentityDocumentNumber { get; set; } = string.Empty;

    [Display(Name = "Estado Activo")]
    public bool IsActive { get; set; }
}
