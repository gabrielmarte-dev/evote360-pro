using Domain.Enums;

namespace Domain.Entities;

public class AnonymousBallot
{
    public required string Id { get; set; }
    public int ElectionId { get; set; }
    public required string AnonymousTokenHash { get; set; }
    public BallotStatus Status { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? FinalizedAt { get; set; }
}