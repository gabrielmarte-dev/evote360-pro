namespace Domain.Interfaces.Generic;

public interface IGenericRepository<T> where T : class
{
    Task<T?> GetByIdAsync(object id);
    Task<IReadOnlyList<T>> GetAllAsync();
    Task<T> AddAsync(T entity);
    Task UpdateAsync(int id, T entity);
    Task DeleteLogicalAsync(int id, T entity);
}
