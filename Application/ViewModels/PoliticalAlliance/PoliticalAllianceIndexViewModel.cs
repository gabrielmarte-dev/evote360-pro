using System.Collections.Generic;

namespace Application.ViewModels.PoliticalAlliance;

public class PoliticalAllianceIndexViewModel
{
    public int LeaderPartyId { get; set; }
    public List<PoliticalAllianceViewModel> Alliances { get; set; } = new();
}
