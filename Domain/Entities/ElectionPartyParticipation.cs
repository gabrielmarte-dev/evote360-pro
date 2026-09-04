namespace Domain.Entities;

public class ElectionPartyParticipation
{
    public int Id { get; set; }
    public int ElectionId { get; set; }
    public int PoliticalPartyId { get; set; }
}
