using Application.Interfaces.Voting;
using System.Security.Cryptography;

namespace Application.Services.Voting;

public class AnonymousTokenProvider : IAnonymousTokenProvider
{
    public string GenerateTokenHash()
    {
        return Convert.ToHexString(RandomNumberGenerator.GetBytes(32)).ToLowerInvariant();
    }
}
