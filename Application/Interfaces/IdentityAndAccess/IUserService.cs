using Application.Dtos.User;

namespace Application.Interfaces.IdentityAndAccess;

public interface IUserService
{
    Task<Result<UserDto>> AuthenticateAsync(string username, string password);
    Task<IReadOnlyList<UserDto>> GetAllUsersAsync();
    Task<Result<UserDto>> GetUserByIdAsync(int id);
    Task<Result<UserDto>> CreateUserAsync(CreateUserDto dto);
    Task<Result<UserDto>> UpdateUserAsync(int id, UpdateUserDto dto, int activeUserId);
    Task<Result> DeleteLogicalAsync(int id, int activeUserId);
}
