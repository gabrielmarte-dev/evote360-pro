using Application.Dtos.PoliticalParty;

namespace Application.Interfaces.PoliticalOrganizations;

public interface ILeaderAssignmentService
{
    Task<int?> GetPoliticalPartyIdByUserIdAsync(int userId);
    Task<IReadOnlyList<PoliticalPartyDto>> GetAvailablePartiesForLeadersAsync(int? editingUserId = null);
    Task<IReadOnlyList<Application.Dtos.Leader.LeaderAssignmentDto>> GetLeaderAssignmentsAsync();
    Task<Result> AssignLeaderAsync(int leaderId, int partyId);
    Task<Result> RemoveAssignmentAsync(int leaderId);
}
