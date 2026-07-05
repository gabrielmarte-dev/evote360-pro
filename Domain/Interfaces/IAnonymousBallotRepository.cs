using Domain.Entities;
using Domain.Interfaces.Generic;

namespace Domain.Interfaces;

public interface IAnonymousBallotRepository : IGenericRepository<AnonymousBallot>
{
    Task UpdateAsync(string id, AnonymousBallot entity);
}