namespace Application.Interfaces.Voting.Verification;

public interface ITesseractOcrService
{
    Task<string> ExtractTextFromImageAsync(byte[] imageBytes);
}
