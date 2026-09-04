using System.ComponentModel.DataAnnotations;

namespace Domain.Enums;

public enum BallotStatus
{
    [Display(Name = "Pendiente")]
    Pending,
    [Display(Name = "Finalizado")]
    Finished
}