namespace Domain.Entities;

public class VoterVerificationCode
{
    public int Id { get; set; }
    public int CitizenId { get; set; }
    public int ElectionId { get; set; }
    public string? CodeHash { get; set; }
    public DateTime GeneratedAt { get; set; }
    public DateTime ExpiresAt { get; set; }
    public bool IsUsed { get; set; }
    public DateTime? UsedAt { get; set; }
}