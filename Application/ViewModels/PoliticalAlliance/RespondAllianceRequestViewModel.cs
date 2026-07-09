using Domain.Enums;

namespace Application.ViewModels.PoliticalAlliance;

public class RespondAllianceRequestViewModel
{
    public int AllianceId { get; set; }
    public AllianceStatus Status { get; set; }
}
