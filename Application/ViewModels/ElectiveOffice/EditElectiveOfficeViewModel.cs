using System.ComponentModel.DataAnnotations;

namespace Application.ViewModels.ElectiveOffice;

public class EditElectiveOfficeViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "El nombre es obligatorio.")]
    [Display(Name = "Nombre")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "La descripción es obligatoria.")]
    [Display(Name = "Descripción")]
    public string Description { get; set; } = string.Empty;

    [Display(Name = "Estado Activo")]
    public bool IsActive { get; set; }
}
