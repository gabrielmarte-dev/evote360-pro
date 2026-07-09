using System;

namespace Application.ViewModels.Candidate;

public class CandidateViewModel
{
    public int Id { get; set; }
    public int PoliticalPartyId { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string? PhotoUrl { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
