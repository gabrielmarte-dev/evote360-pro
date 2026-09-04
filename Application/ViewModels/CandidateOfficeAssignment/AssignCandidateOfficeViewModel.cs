using Microsoft.AspNetCore.Mvc.Rendering;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Application.ViewModels.CandidateOfficeAssignment;

public class AssignCandidateOfficeViewModel
{
    [Required(ErrorMessage = "Debe seleccionar un candidato.")]
    [Display(Name = "Candidato")]
    public int CandidateId { get; set; }

    [Required(ErrorMessage = "Debe seleccionar un puesto electivo.")]
    [Display(Name = "Puesto Electivo")]
    public int ElectiveOfficeId { get; set; }

    public List<SelectListItem> AvailableCandidates { get; set; } = new();
    public List<SelectListItem> AvailableOffices { get; set; } = new();
}
