using Domain.Entities;
using Domain.Interfaces;
using Persistence.Context;
using Persistence.Repositories.Generic;

namespace Persistence.Repositories;

public class CandidateRepository : LogicalDeleteRepository<Candidate>, ICandidateRepository
{
    public CandidateRepository(ApplicationDbContext dbContext) : base(dbContext)
    {
    }
}
