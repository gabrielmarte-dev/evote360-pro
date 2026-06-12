using Application.Dtos.CandidateOfficeAssignment;
using Application.ViewModels.CandidateOfficeAssignment;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Application.Interfaces;

public interface ICandidateOfficeAssignmentService
{
    Task<IReadOnlyList<CandidateOfficeAssignmentDto>> GetActiveAssignmentsByPartyAsync(int partyId);
    Task<AssignCandidateOfficeViewModel> GetAssignFormModelAsync(int partyId);
    Task<Result<CandidateOfficeAssignmentDto>> AssignCandidateAsync(int partyId, AssignCandidateOfficeDto dto);
    Task<Result> RemoveAssignmentAsync(int assignmentId, int partyId);
}
