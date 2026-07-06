using Domain.Interfaces.Generic;
using Persistence.Context;

namespace Persistence.Repositories.Generic;

public class LogicalDeleteRepository<T> : GenericRepository<T>, ILogicalDeleteRepository<T> where T : class
{
    public LogicalDeleteRepository(ApplicationDbContext dbContext) : base(dbContext)
    {
    }

    public async Task DeleteLogicalAsync(int id, T entity)
    {
        var property = typeof(T).GetProperty("IsActive");
        if (property != null && property.PropertyType == typeof(bool))
        {
            property.SetValue(entity, false);
            await UpdateAsync(id, entity);
        }
    }
}
