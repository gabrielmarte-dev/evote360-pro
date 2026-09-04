using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace Application.ViewModels.PoliticalParty;

public class CreatePoliticalPartyViewModel
{
    [Required(ErrorMessage = "El nombre del partido es obligatorio.")]
    [Display(Name = "Nombre del Partido")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "La descripción es obligatoria.")]
    [Display(Name = "Descripción")]
    public string Description { get; set; } = string.Empty;

    [Required(ErrorMessage = "Las siglas son obligatorias.")]
    [Display(Name = "Siglas")]
    public string Acronym { get; set; } = string.Empty;

    [Display(Name = "Logo del Partido")]
    public IFormFile? Logo { get; set; }
}
