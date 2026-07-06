using Domain.Entities;
using Domain.Interfaces;
using Persistence.Context;
using Persistence.Repositories.Generic;

namespace Persistence.Repositories;

public class ElectionParticipationRepository : GenericRepository<ElectionParticipation>, IElectionParticipationRepository
{
    public ElectionParticipationRepository(ApplicationDbContext dbContext) : base(dbContext)
    {
    }
}
