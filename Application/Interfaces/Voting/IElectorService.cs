using Application.Dtos.Citizen;
using Application.Dtos.Elector;

namespace Application.Interfaces.Voting;

public interface IElectorService
{
    Task<Result<CitizenDto>> VerifyElectorDocumentAsync(string identityDocumentNumber);
    Task<Result> ValidateOcrAsync(int citizenId, byte[] imageBytes);
    Task<Result> SendOtpAsync(int citizenId);
    Task<Result> ValidateOtpAsync(int citizenId, string code);
    Task<Result<string>> StartBallotAsync(int citizenId);
    Task<Result<List<ElectorOfficeDto>>> GetAvailableOfficesAsync(int citizenId, string ballotId);
    Task<Result<ElectorOfficeDetailsDto>> GetOfficeDetailsForVotingAsync(int citizenId, string ballotId, int officeId);
    Task<Result> SaveVoteAsync(int citizenId, string ballotId, int officeId, int? selectedAssignmentId);
    Task<Result> FinalizeVotingAsync(int citizenId, string ballotId);
}
