using Domain.Entities;
using Domain.Interfaces.Generic;

namespace Domain.Interfaces;

public interface IVoterVerificationCodeRepository : IGenericRepository<VoterVerificationCode>
{
    Task<VoterVerificationCode?> GetLatestUnusedCodeAsync(int citizenId, int electionId);
}