namespace Application.Interfaces.Voting;

public interface IAnonymousTokenProvider
{
    string GenerateTokenHash();
}
