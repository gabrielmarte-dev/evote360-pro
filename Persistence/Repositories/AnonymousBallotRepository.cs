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

    public async Task UpdateAsync(string id, AnonymousBallot entity)
    {
        var entry = await _dbSet.FindAsync(id);
        if (entry == null) return;

        _dbSet.Entry(entry).CurrentValues.SetValues(entity);
    }
}
