using Domain.Entities;
using Domain.Interfaces.Generic;

namespace Domain.Interfaces;

public interface IPoliticalAllianceRepository : IGenericRepository<PoliticalAlliance>
{
    Task<PoliticalAlliance?> GetActiveAllianceAsync(int partyAId, int partyBId);
}