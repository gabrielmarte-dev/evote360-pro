using Domain.Entities;
using Domain.Interfaces.Generic;

namespace Domain.Interfaces;

public interface ICitizenRepository : IGenericRepository<Citizen>
{
    Task<Citizen?> GetByIdentDocumentAsync(string docNumber);
}