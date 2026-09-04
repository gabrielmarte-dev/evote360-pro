namespace Application.Interfaces.Voting.Verification;


public interface IOtpService
{
    Task<Result> SendOtpAsync(int citizenId);
    Task<Result> ValidateOtpAsync(int citizenId, string code);
}
