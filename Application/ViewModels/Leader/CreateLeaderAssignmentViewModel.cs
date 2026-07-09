using Microsoft.AspNetCore.Mvc.Rendering;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Application.ViewModels.Leader;

public class CreateLeaderAssignmentViewModel
{
    [Required(ErrorMessage = "Debe seleccionar un dirigente político.")]
    [Display(Name = "Dirigente Político")]
    public int LeaderId { get; set; }

    [Required(ErrorMessage = "Debe seleccionar un partido político.")]
    [Display(Name = "Partido Político")]
    public int PartyId { get; set; }

    public List<SelectListItem> AvailableLeaders { get; set; } = new();
    public List<SelectListItem> AvailableParties { get; set; } = new();
}
