namespace Domain.Entities;

public class Candidate
{
    public int Id { get; set; }
    public int PoliticalPartyId { get; set; }
    public required string FirstName { get; set; }
    public required string LastName { get; set; }
    public string? PhotoUrl { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}