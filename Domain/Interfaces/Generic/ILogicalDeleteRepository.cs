namespace Domain.Interfaces.Generic;

public interface ILogicalDeleteRepository<T> : IGenericRepository<T> where T : class
{
    Task DeleteLogicalAsync(int id, T entity);
}
