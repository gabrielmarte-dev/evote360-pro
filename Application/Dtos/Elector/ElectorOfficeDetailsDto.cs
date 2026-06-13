using System.Collections.Generic;

namespace Application.Dtos.Elector;

public class ElectorOfficeDetailsDto
{
    public int OfficeId { get; set; }
    public string OfficeName { get; set; } = string.Empty;
    public string OfficeDescription { get; set; } = string.Empty;
    public List<ElectorCandidateDto> Candidates { get; set; } = new();
    public int? SelectedAssignmentId { get; set; } // ID of previously selected assignment, or -1 if None was chosen
}
