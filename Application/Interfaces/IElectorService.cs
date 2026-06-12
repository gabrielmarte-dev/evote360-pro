using Application.Common;
using Application.Dtos.Citizen;
using System.Threading.Tasks;

namespace Application.Interfaces;

public interface IElectorService
{
    Task<Result<CitizenDto>> VerifyElectorDocumentAsync(string identityDocumentNumber);
    Task<Result> ValidateOcrAsync(int citizenId, byte[] imageBytes);
    Task<Result> SendOtpAsync(int citizenId);
    Task<Result> ValidateOtpAsync(int citizenId, string code);
}
