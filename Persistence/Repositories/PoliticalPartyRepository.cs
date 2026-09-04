using Domain.Entities;
using Domain.Interfaces;
using Persistence.Context;
using Persistence.Repositories.Generic;

namespace Persistence.Repositories;

public class PoliticalPartyRepository : LogicalDeleteRepository<PoliticalParty>, IPoliticalPartyRepository
{
    public PoliticalPartyRepository(ApplicationDbContext dbContext) : base(dbContext)
    {
    }
}
