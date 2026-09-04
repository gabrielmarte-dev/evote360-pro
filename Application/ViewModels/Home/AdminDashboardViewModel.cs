using System.Collections.Generic;
using Application.ViewModels.Elecciones;

namespace Application.ViewModels.Home;

public class AdminDashboardViewModel
{
    public int TotalCitizens { get; set; }
    public int TotalActiveParties { get; set; }
    public ElectionViewModel? ActiveElection { get; set; }
    public List<int> HistoricalYears { get; set; } = new();
    public int? SelectedYear { get; set; }
    public List<ElectionViewModel> HistoricalElections { get; set; } = new();
}
