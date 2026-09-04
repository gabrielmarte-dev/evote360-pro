using System.ComponentModel.DataAnnotations;

namespace Domain.Enums;

public enum CandidacyType
{
    [Display(Name = "Propio")]
    Own,
    [Display(Name = "Aliado")]
    Ally
}