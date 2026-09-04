namespace Application.Interfaces.Voting.Verification;

public interface IDocumentVerificationService
{
    Task<Result> ValidateOcrAsync(int citizenId, byte[] imageBytes);
}
