using Application.ViewModels.Leader;

namespace Application.Interfaces.PoliticalOrganizations;

public interface ILeadersService
{
    Task<LeaderDashboardViewModel?> GetDashboardAsync(int userId);
}