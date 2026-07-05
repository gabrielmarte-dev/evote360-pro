namespace Domain.Entities;

public class ElectionCandidateParticipation
{
    public int Id { get; set; }
    public int ElectionId { get; set; }
    public int CandidateId { get; set; }
}
