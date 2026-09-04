using Domain.Enums;
using System;

namespace Application.ViewModels.Elecciones;

public class ElectionViewModel
{
    public int Id { get; set; }
    public string Name { get; set; } = null!;
    public DateOnly ElectionDate { get; set; }
    public ElectionStatus Status { get; set; }
    public string? Description { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? ActivatedAt { get; set; }
    public DateTime? FinalizedAt { get; set; }

    // Propiedades para estadísticas históricas
    public int PartiesCount { get; set; }
    public int CandidatesCount { get; set; }
    public int CitizensVotedCount { get; set; }
}
