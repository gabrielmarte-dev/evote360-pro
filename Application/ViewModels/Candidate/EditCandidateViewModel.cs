using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace Application.ViewModels.Candidate;

public class EditCandidateViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "El nombre es obligatorio.")]
    [Display(Name = "Nombre")]
    public string FirstName { get; set; } = string.Empty;

    [Required(ErrorMessage = "El apellido es obligatorio.")]
    [Display(Name = "Apellido")]
    public string LastName { get; set; } = string.Empty;

    public string? PhotoUrl { get; set; }

    [Display(Name = "Nueva Foto del Candidato")]
    public IFormFile? Photo { get; set; }

    [Display(Name = "Estado Activo")]
    public bool IsActive { get; set; }
}
