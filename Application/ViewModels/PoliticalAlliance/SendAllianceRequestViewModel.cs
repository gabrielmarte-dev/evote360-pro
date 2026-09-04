using Application.ViewModels.PoliticalParty;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Application.ViewModels.PoliticalAlliance;

public class SendAllianceRequestViewModel
{
    [Required(ErrorMessage = "Debe seleccionar un partido político.")]
    [Display(Name = "Partido Político Destinatario")]
    public int ReceivingPartyId { get; set; }

    public List<PoliticalPartyViewModel> AvailableParties { get; set; } = new();
}
