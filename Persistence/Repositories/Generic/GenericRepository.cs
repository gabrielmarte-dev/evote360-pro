using Domain.Interfaces.Generic;
using Microsoft.EntityFrameworkCore;
using Persistence.Context;

namespace Persistence.Repositories.Generic;

public class GenericRepository<T> : IGenericRepository<T> where T : class
{
    protected readonly ApplicationDbContext _dbContext;
    protected readonly DbSet<T> _dbSet;

    public GenericRepository(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
        _dbSet = _dbContext.Set<T>();
    }

    public async Task<T?> GetByIdAsync(object id)
    {
        return await _dbSet.FindAsync(id);
    }

    public async Task<IReadOnlyList<T>> GetAllAsync()
    {
        return await _dbSet.ToListAsync();
    }

    public async Task<T> AddAsync(T entity)
    {
        await _dbSet.AddAsync(entity);
        return entity;
    }

    public async Task UpdateAsync(int id, T entity)
    {
        var entry = await _dbSet.FindAsync(id);
        if (entry == null) return;

        _dbSet.Entry(entry).CurrentValues.SetValues(entity);
    }

    public async Task DeleteLogicalAsync(int id, T entity)
    {
        var isActiveProperty = typeof(T).GetProperty("IsActive");
        if (isActiveProperty != null && isActiveProperty.PropertyType == typeof(bool))
        {
            isActiveProperty.SetValue(entity, false);

            var updatedAtProperty = typeof(T).GetProperty("UpdatedAt");
            if (updatedAtProperty != null && updatedAtProperty.PropertyType == typeof(DateTime))
            {
                updatedAtProperty.SetValue(entity, DateTime.Now);
            }

            await UpdateAsync(id, entity);
        }
        else
        {
            throw new InvalidOperationException($"The entity {typeof(T).Name} does not support logical deletion because it lacks an 'IsActive' property.");
        }
    }
}