using Application.Dtos.Elector;

namespace Application.Interfaces.Voting;

public interface IBallotVotingService
{
    Task<Result<string>> StartBallotAsync(int citizenId);
    Task<Result<List<ElectorOfficeDto>>> GetAvailableOfficesAsync(int citizenId, string ballotId);
    Task<Result<ElectorOfficeDetailsDto>> GetOfficeDetailsForVotingAsync(int citizenId, string ballotId, int officeId);
    Task<Result> SaveVoteAsync(int citizenId, string ballotId, int officeId, int? selectedAssignmentId);
}
