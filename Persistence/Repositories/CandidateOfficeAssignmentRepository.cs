using Domain.Entities;
using Domain.Interfaces;
using Persistence.Context;
using Persistence.Repositories.Generic;

namespace Persistence.Repositories;

public class CandidateOfficeAssignmentRepository : GenericRepository<CandidateOfficeAssignment>, ICandidateOfficeAssignmentRepository
{
    public CandidateOfficeAssignmentRepository(ApplicationDbContext dbContext) : base(dbContext)
    {
    }
}
