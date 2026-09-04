using Domain.Enums;

namespace Application.Dtos.Election;

public class ElectionDto
{
    public int Id { get; set; }
    public string Name { get; set; } = null!;
    public DateOnly ElectionDate { get; set; }
    public ElectionStatus Status { get; set; }
    public string? Description { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? ActivatedAt { get; set; }
    public DateTime? FinalizedAt { get; set; }
}
