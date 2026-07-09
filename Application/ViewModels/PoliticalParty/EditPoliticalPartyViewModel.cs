using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace Application.ViewModels.PoliticalParty;

public class EditPoliticalPartyViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "El nombre del partido es obligatorio.")]
    [Display(Name = "Nombre del Partido")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "La descripción es obligatoria.")]
    [Display(Name = "Descripción")]
    public string Description { get; set; } = string.Empty;

    [Required(ErrorMessage = "Las siglas son obligatorias.")]
    [Display(Name = "Siglas")]
    public string Acronym { get; set; } = string.Empty;

    public string? LogoUrl { get; set; }

    [Display(Name = "Nuevo Logo del Partido")]
    public IFormFile? Logo { get; set; }

    [Display(Name = "Estado Activo")]
    public bool IsActive { get; set; }
}
