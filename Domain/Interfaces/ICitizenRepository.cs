using Domain.Entities;
using Domain.Interfaces.Generic;

namespace Domain.Interfaces;

public interface ICitizenRepository : ILogicalDeleteRepository<Citizen>
{
    Task<Citizen?> GetByIdentDocumentAsync(string docNumber);
}