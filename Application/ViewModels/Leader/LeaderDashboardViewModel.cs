using System.Collections.Generic;
using Application.ViewModels.ElectiveOffice;

namespace Application.ViewModels.Leader;

public class LeaderDashboardViewModel
{
    public string PartyName { get; set; } = string.Empty;
    public string PartyAcronym { get; set; } = string.Empty;
    public string? PartyLogoUrl { get; set; }
    public int TotalCandidates { get; set; }
    public int ActiveAlliances { get; set; }
    public int PendingAlliances { get; set; }
    public List<ElectiveOfficeViewModel> UnassignedOffices { get; set; } = new();

    // Nuevas propiedades requeridas por el checklist
    public int ActiveCandidatesCount { get; set; }
    public int InactiveCandidatesCount { get; set; }
    public int AssignedCandidatesCount { get; set; }
    public int ActiveAlliancesCount { get; set; }
    public int PendingReceivedAlliancesCount { get; set; }
}
