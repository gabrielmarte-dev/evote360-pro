namespace Domain.Entities;

public class ElectionParticipation
{
    public int Id { get; set; }
    public int CitizenId { get; set; }
    public int ElectionId { get; set; }
    public bool OcrValidated { get; set; }
    public bool CodeValidated { get; set; }
    public bool VotingCompleted { get; set; }
    public bool SummarySent { get; set; }
    public DateTime StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
}