using Domain.Entities;
using Domain.Enums;
using Domain.Interfaces;
using Microsoft.EntityFrameworkCore;
using Persistence.Context;
using Persistence.Repositories.Generic;

namespace Persistence.Repositories;

public class ElectionRepository : GenericRepository<Election>, IElectionRepository
{
    public ElectionRepository(ApplicationDbContext dbContext) : base(dbContext)
    {
    }

    public async Task<Election?> GetActiveElectionAsync()
    {
        return await _dbSet.FirstOrDefaultAsync(e => e.Status == ElectionStatus.Active);
    }
}
