using Domain.Entities;
using Domain.Interfaces.Generic;

namespace Domain.Interfaces;

public interface IElectionRepository : IGenericRepository<Election>
{
    Task<Election?> GetActiveElectionAsync();
}