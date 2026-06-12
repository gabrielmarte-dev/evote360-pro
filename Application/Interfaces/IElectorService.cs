using Application.Common;
using Application.Dtos.Citizen;
using Application.Dtos.Elector;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Application.Interfaces;

public interface IElectorService
{
    Task<Result<CitizenDto>> VerifyElectorDocumentAsync(string identityDocumentNumber);
    Task<Result> ValidateOcrAsync(int citizenId, byte[] imageBytes);
    Task<Result> SendOtpAsync(int citizenId);
    Task<Result> ValidateOtpAsync(int citizenId, string code);
    Task<Result<List<ElectorOfficeDto>>> GetAvailableOfficesAsync(int citizenId);
    Task<Result<ElectorOfficeDetailsDto>> GetOfficeDetailsForVotingAsync(int citizenId, int officeId);
    Task<Result> SaveVoteAsync(int citizenId, int officeId, int? selectedAssignmentId);
    Task<Result> FinalizeVotingAsync(int citizenId);
}
