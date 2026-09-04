using Domain.Entities;
using Domain.Interfaces;
using Microsoft.EntityFrameworkCore;
using Persistence.Context;
using Persistence.Repositories.Generic;

namespace Persistence.Repositories;

public class VoterVerificationCodeRepository : GenericRepository<VoterVerificationCode>, IVoterVerificationCodeRepository
{
    public VoterVerificationCodeRepository(ApplicationDbContext dbContext) : base(dbContext)
    {
    }

    public async Task<VoterVerificationCode?> GetLatestUnusedCodeAsync(int citizenId, int electionId)
    {
        return await _dbSet
            .Where(vvc => vvc.CitizenId == citizenId && vvc.ElectionId == electionId && !vvc.IsUsed && vvc.ExpiresAt > DateTime.UtcNow)
            .OrderByDescending(vvc => vvc.GeneratedAt)
            .FirstOrDefaultAsync();
    }
}
