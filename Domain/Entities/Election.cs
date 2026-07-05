using Domain.Enums;

namespace Domain.Entities;

public class Election
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public DateOnly ElectionDate { get; set; }
    public ElectionStatus Status { get; set; }
    public string? Description { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? ActivatedAt { get; set; }
    public DateTime? FinalizedAt { get; set; }
}