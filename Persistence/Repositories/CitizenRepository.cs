using Domain.Entities;
using Domain.Interfaces;
using Microsoft.EntityFrameworkCore;
using Persistence.Context;
using Persistence.Repositories.Generic;

namespace Persistence.Repositories;

public class CitizenRepository : LogicalDeleteRepository<Citizen>, ICitizenRepository
{
    public CitizenRepository(ApplicationDbContext dbContext) : base(dbContext)
    {
    }

    public async Task<Citizen?> GetByIdentDocumentAsync(string docNumber)
    {
        return await _dbSet.FirstOrDefaultAsync(c => c.IdentityDocumentNumber == docNumber);
    }
}
