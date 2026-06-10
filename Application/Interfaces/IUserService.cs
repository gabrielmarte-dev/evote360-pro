using Application.Dtos.User;

namespace Application.Interfaces;

public interface IUserService
{
    Task<Result<UserDto>> AuthenticateAsync(string username, string password);
}
