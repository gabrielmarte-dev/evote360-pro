using System.ComponentModel.DataAnnotations;

namespace Application.ViewModels.Elector;

public class VerifyOtpViewModel
{
    [Required(ErrorMessage = "Debe ingresar el código de verificación enviado a su correo electrónico.")]
    [StringLength(6, MinimumLength = 6, ErrorMessage = "El código de verificación debe tener exactamente 6 dígitos.")]
    [RegularExpression(@"^\d{6}$", ErrorMessage = "El código de verificación debe ser únicamente numérico.")]
    public string Code { get; set; } = string.Empty;

    public string MaskedEmail { get; set; } = string.Empty;
}
