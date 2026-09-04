using Domain.Entities;
using Domain.Interfaces.Generic;

namespace Domain.Interfaces;

public interface IUserRepository : ILogicalDeleteRepository<User>
{
    Task<User?> GetByUsernameAsync(string username);
}