using System.ComponentModel.DataAnnotations;

namespace Application.Dtos.PoliticalAlliance;

public class SendAllianceRequestDto
{
    [Required(ErrorMessage = "El partido receptor es obligatorio.")]
    public int ReceivingPartyId { get; set; }
}
