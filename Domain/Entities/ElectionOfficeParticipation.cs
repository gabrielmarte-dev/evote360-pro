namespace Domain.Entities;

public class ElectionOfficeParticipation
{
    public int Id { get; set; }
    public int ElectionId { get; set; }
    public int ElectiveOfficeId { get; set; }
}
