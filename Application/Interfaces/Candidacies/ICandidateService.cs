using Application.Dtos.Candidate;

namespace Application.Interfaces.Candidacies;

public interface ICandidateService
{
    Task<IReadOnlyList<CandidateDto>> GetCandidatesByPartyAsync(int partyId);
    Task<Result<CandidateDto>> GetCandidateByIdAsync(int id, int partyId);
    Task<Result<CandidateDto>> CreateCandidateAsync(CreateCandidateDto dto, int partyId);
    Task<Result<CandidateDto>> UpdateCandidateAsync(int id, UpdateCandidateDto dto, int partyId);
    Task<Result> DeleteLogicalAsync(int id, int partyId);
}
