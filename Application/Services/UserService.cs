using Application.Dtos.User;
using Application.Interfaces;
using Domain.Interfaces;
using Domain.Enums;

namespace Application.Services;

public class UserService : IUserService
{
    private readonly IUserRepository _userRepository;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IPoliticalPartyRepository _politicalPartyRepository;

    public UserService(
        IUserRepository userRepository, 
        IPasswordHasher passwordHasher,
        IPoliticalPartyRepository politicalPartyRepository)
    {
        _userRepository = userRepository;
        _passwordHasher = passwordHasher;
        _politicalPartyRepository = politicalPartyRepository;
    }

    public async Task<Result<UserDto>> AuthenticateAsync(string username, string password)
    {
        var user = await _userRepository.GetByUsernameAsync(username);
        if (user == null)
        {
            return Result<UserDto>.Failure("Los datos de acceso son inválidos.");
        }

        if (!user.IsActive)
        {
            return Result<UserDto>.Failure("El usuario está inactivo.");
        }

        bool isPasswordValid = _passwordHasher.VerifyPassword(password, user.PasswordHash);
        if (!isPasswordValid)
        {
            return Result<UserDto>.Failure("Los datos de acceso son inválidos.");
        }

        if (user.Role == UserRole.Leader)
        {
            if (!user.PoliticalPartyId.HasValue)
            {
                return Result<UserDto>.Failure("No tiene un partido político asignado, por lo tanto no puede iniciar sesión. Por favor, póngase en contacto con un administrador.");
            }

            var party = await _politicalPartyRepository.GetByIdAsync(user.PoliticalPartyId.Value);
            if (party == null || !party.IsActive)
            {
                return Result<UserDto>.Failure("El partido político asignado está inactivo, por lo tanto no puede iniciar sesión. Por favor, póngase en contacto con un administrador.");
            }
        }

        var userDto = new UserDto
        {
            Id = user.Id,
            FirstName = user.FirstName,
            LastName = user.LastName,
            Email = user.Email,
            Username = user.Username,
            Role = user.Role,
            PoliticalPartyId = user.PoliticalPartyId
        };

        return Result<UserDto>.Success(userDto);
    }
}

