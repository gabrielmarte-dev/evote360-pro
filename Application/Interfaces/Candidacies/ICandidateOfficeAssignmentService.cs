using Application.Dtos.CandidateOfficeAssignment;
using Application.ViewModels.CandidateOfficeAssignment;

namespace Application.Interfaces.Candidacies;

public interface ICandidateOfficeAssignmentService
{
    Task<IReadOnlyList<CandidateOfficeAssignmentDto>> GetActiveAssignmentsByPartyAsync(int partyId);
    Task<AssignCandidateOfficeViewModel> GetAssignFormModelAsync(int partyId);
    Task<Result<CandidateOfficeAssignmentDto>> AssignCandidateAsync(int partyId, AssignCandidateOfficeDto dto);
    Task<Result> RemoveAssignmentAsync(int assignmentId, int partyId);
}
