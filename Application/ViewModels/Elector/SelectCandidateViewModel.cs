using System.ComponentModel.DataAnnotations;

namespace Application.ViewModels.Elector;

public class SelectCandidateViewModel
{
    public int OfficeId { get; set; }
    
    [Required(ErrorMessage = "Debe seleccionar un candidato antes de votar.")]
    public int? SelectedAssignmentId { get; set; } // Can be -1 (None) or the assignment ID
}
