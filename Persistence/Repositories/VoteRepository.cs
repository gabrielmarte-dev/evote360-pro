using Domain.Entities;
using Domain.Interfaces;
using Persistence.Context;
using Persistence.Repositories.Generic;

namespace Persistence.Repositories;

public class VoteRepository : GenericRepository<Vote>, IVoteRepository
{
    public VoteRepository(ApplicationDbContext dbContext) : base(dbContext)
    {
    }
}
