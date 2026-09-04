using System.ComponentModel.DataAnnotations;

namespace Domain.Enums;

public enum AllianceStatus
{
    [Display(Name = "Pendiente")]
    Pending,
    [Display(Name = "Aceptada")]
    Accepted,
    [Display(Name = "Rechazada")]
    Rejected
}