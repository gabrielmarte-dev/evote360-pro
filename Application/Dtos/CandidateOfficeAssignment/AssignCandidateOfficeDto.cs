using System.ComponentModel.DataAnnotations;

namespace Application.Dtos.CandidateOfficeAssignment;

public class AssignCandidateOfficeDto
{
    [Required(ErrorMessage = "Debe seleccionar un candidato.")]
    public int CandidateId { get; set; }

    [Required(ErrorMessage = "Debe seleccionar un puesto electivo.")]
    public int ElectiveOfficeId { get; set; }
}
