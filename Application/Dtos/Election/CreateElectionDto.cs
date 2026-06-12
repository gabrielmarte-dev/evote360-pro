using System;

namespace Application.Dtos.Election;

public class CreateElectionDto
{
    public string Name { get; set; } = null!;
    public DateOnly ElectionDate { get; set; }
    public string? Description { get; set; }
}
