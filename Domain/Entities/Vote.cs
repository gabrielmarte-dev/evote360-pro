namespace Domain.Entities;

public class Vote
{
    public int Id { get; set; }
    public required string AnonymousBallotId { get; set; }
    public int ElectionId { get; set; }
    public int ElectiveOfficeId { get; set; }
    public int? CandidateId { get; set; }
    public int? PoliticalPartyId { get; set; }
    public bool IsNoneOption { get; set; }
    public DateTime SelectedAt { get; set; }
}