namespace Application.Interfaces.Voting.Verification;

public interface IOcrEngine
{
    Task<string> ExtractTextAsync(byte[] imageBytes);
}
