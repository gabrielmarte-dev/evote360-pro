using Domain.Entities;
using Domain.Interfaces;
using Persistence.Context;
using Persistence.Repositories.Generic;

namespace Persistence.Repositories;

public class AnonymousBallotRepository : GenericRepository<AnonymousBallot>, IAnonymousBallotRepository
{
    public AnonymousBallotRepository(ApplicationDbContext dbContext) : base(dbContext)
    {
    }
}
