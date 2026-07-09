using Application.ViewModels.Elecciones;

namespace Application.Interfaces.Administration;
public interface IAdminService
{
    Task<int> GetTotalCitizensAsync();
    Task<int> GetTotalActivePartiesAsync();
    Task<ElectionViewModel?> GetActiveElectionAsync();
    Task<List<int>> GetHistoricalElectionYearsAsync();
    Task<List<ElectionViewModel>> GetHistoricalElectionsByYearAsync(int year);
}