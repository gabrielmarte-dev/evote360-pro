using Domain.Entities;
using Domain.Enums;
using Domain.Interfaces;
using Microsoft.EntityFrameworkCore;
using Persistence.Context;
using Persistence.Repositories.Generic;

namespace Persistence.Repositories;

public class PoliticalAllianceRepository : GenericRepository<PoliticalAlliance>, IPoliticalAllianceRepository
{
    public PoliticalAllianceRepository(ApplicationDbContext dbContext) : base(dbContext)
    {
    }

    public async Task<PoliticalAlliance?> GetActiveAllianceAsync(int partyAId, int partyBId)
    {
        return await _dbSet.FirstOrDefaultAsync(pa => 
            pa.IsActive && 
            pa.Status == AllianceStatus.Accepted && 
            ((pa.RequestingPartyId == partyAId && pa.ReceivingPartyId == partyBId) || 
             (pa.RequestingPartyId == partyBId && pa.ReceivingPartyId == partyAId)));
    }
}
