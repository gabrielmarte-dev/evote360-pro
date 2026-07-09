namespace Application.Dtos.Elector;

public class ElectorCandidateDto
{
    public int AssignmentId { get; set; }
    public int CandidateId { get; set; }
    public string CandidateName { get; set; } = string.Empty;
    public string? PhotoUrl { get; set; }
    public int PartyId { get; set; }
    public string PartyName { get; set; } = string.Empty;
    public string? PartyLogoUrl { get; set; }
}
