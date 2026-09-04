using System;
using System.ComponentModel.DataAnnotations;

namespace Application.ViewModels.Elecciones;

public class CreateElectionViewModel
{
    [Required(ErrorMessage = "El nombre de la elección es obligatorio.")]
    [Display(Name = "Nombre de la Elección")]
    [StringLength(100, ErrorMessage = "El nombre no puede superar los 100 caracteres.")]
    public string Name { get; set; } = null!;

    [Required(ErrorMessage = "La fecha de la elección es obligatoria.")]
    [Display(Name = "Fecha de la Elección")]
    [DataType(DataType.Date)]
    public DateOnly ElectionDate { get; set; } = DateOnly.FromDateTime(DateTime.Now);

    [Display(Name = "Descripción")]
    [StringLength(250, ErrorMessage = "La descripción no puede superar los 250 caracteres.")]
    public string? Description { get; set; }
}
