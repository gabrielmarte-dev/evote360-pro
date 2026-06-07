using System.ComponentModel.DataAnnotations;

namespace Domain.Enums;

public enum AllianceStatus
{
    [Display(Name = "Pediente")]
    Pending,
    [Display(Name = "Aceptada")]
    Accepted,
    [Display(Name = "Rechazada")]
    Rejected
}