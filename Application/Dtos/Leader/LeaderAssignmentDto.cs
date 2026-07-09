namespace Application.Dtos.Leader;

public class LeaderAssignmentDto
{
    public int LeaderId { get; set; }
    public string LeaderFullName { get; set; } = null!;
    public string Username { get; set; } = null!;
    public int PartyId { get; set; }
    public string PartyName { get; set; } = null!;
    public string PartyAcronym { get; set; } = null!;
    public bool IsLeaderActive { get; set; }
    public bool IsPartyActive { get; set; }
}
