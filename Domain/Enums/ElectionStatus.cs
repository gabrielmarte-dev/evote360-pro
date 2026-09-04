using System.ComponentModel.DataAnnotations;

namespace Domain.Enums;

public enum ElectionStatus
{
    [Display(Name = "Pendiente")]
    Pending,
    [Display(Name = "Activa")]
    Active,
    [Display(Name = "Finalizada")]
    Finished
}