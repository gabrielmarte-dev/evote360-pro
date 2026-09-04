using System.ComponentModel.DataAnnotations;

namespace Application.ViewModels.Elector;

public class VerifyElectorDocumentViewModel
{
    [Required(ErrorMessage = "El número de documento de identidad es requerido.")]
    [RegularExpression(@"^\d{11}$", ErrorMessage = "El documento de identidad debe tener exactamente 11 dígitos numéricos.")]
    public string IdentityDocumentNumber { get; set; } = null!;

    public string? ElectionName { get; set; }
}
