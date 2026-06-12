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
    private readonly IUnitOfWork _unitOfWork;

    public UserService(
        IUserRepository userRepository, 
        IPasswordHasher passwordHasher,
        IPoliticalPartyRepository politicalPartyRepository,
        IUnitOfWork unitOfWork)
    {
        _userRepository = userRepository;
        _passwordHasher = passwordHasher;
        _politicalPartyRepository = politicalPartyRepository;
        _unitOfWork = unitOfWork;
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
            PoliticalPartyId = user.PoliticalPartyId,
            IsActive = user.IsActive
        };

        return Result<UserDto>.Success(userDto);
    }

    public async Task<IReadOnlyList<UserDto>> GetAllUsersAsync()
    {
        var users = await _userRepository.GetAllAsync();
        return users.Select(u => new UserDto
        {
            Id = u.Id,
            FirstName = u.FirstName,
            LastName = u.LastName,
            Email = u.Email,
            Username = u.Username,
            Role = u.Role,
            PoliticalPartyId = u.PoliticalPartyId,
            IsActive = u.IsActive
        }).ToList();
    }

    public async Task<Result<UserDto>> GetUserByIdAsync(int id)
    {
        var user = await _userRepository.GetByIdAsync(id);
        if (user == null)
        {
            return Result<UserDto>.Failure("El usuario no existe.");
        }

        var dto = new UserDto
        {
            Id = user.Id,
            FirstName = user.FirstName,
            LastName = user.LastName,
            Email = user.Email,
            Username = user.Username,
            Role = user.Role,
            PoliticalPartyId = user.PoliticalPartyId,
            IsActive = user.IsActive
        };

        return Result<UserDto>.Success(dto);
    }

    public async Task<Result<UserDto>> CreateUserAsync(CreateUserDto dto)
    {
        // Validar unicidad del Username (case-insensitive)
        var existingUser = await _userRepository.GetByUsernameAsync(dto.Username.Trim());
        if (existingUser != null)
        {
            return Result<UserDto>.Failure("El nombre de usuario ya está registrado.");
        }

        int? politicalPartyId = dto.Role == UserRole.Admin ? null : dto.PoliticalPartyId;

        if (dto.Role == UserRole.Leader)
        {
            if (!politicalPartyId.HasValue)
            {
                return Result<UserDto>.Failure("Debe seleccionar un partido político para el dirigente.");
            }

            var users = await _userRepository.GetAllAsync();
            bool partyAlreadyAssigned = users.Any(u => u.Role == UserRole.Leader && u.PoliticalPartyId == politicalPartyId);
            if (partyAlreadyAssigned)
            {
                return Result<UserDto>.Failure("El partido político ya tiene un dirigente asignado.");
            }
        }

        // Cifrado de la contraseña
        string passwordHash = _passwordHasher.HashPassword(dto.Password);

        var user = new Domain.Entities.User
        {
            FirstName = dto.FirstName.Trim(),
            LastName = dto.LastName.Trim(),
            Email = dto.Email.Trim(),
            Username = dto.Username.Trim(),
            PasswordHash = passwordHash,
            Role = dto.Role,
            PoliticalPartyId = politicalPartyId,
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        await _userRepository.AddAsync(user);
        await _unitOfWork.SaveChangesAsync();

        var resultDto = new UserDto
        {
            Id = user.Id,
            FirstName = user.FirstName,
            LastName = user.LastName,
            Email = user.Email,
            Username = user.Username,
            Role = user.Role,
            PoliticalPartyId = user.PoliticalPartyId,
            IsActive = user.IsActive
        };

        return Result<UserDto>.Success(resultDto);
    }

    public async Task<Result<UserDto>> UpdateUserAsync(int id, UpdateUserDto dto, int activeUserId)
    {
        var user = await _userRepository.GetByIdAsync(id);
        if (user == null)
        {
            return Result<UserDto>.Failure("El usuario no existe.");
        }

        // Si se intenta desactivar a sí mismo, bloquear
        if (id == activeUserId && !dto.IsActive && user.IsActive)
        {
            return Result<UserDto>.Failure("No puede desactivar su propio usuario.");
        }

        // Validar unicidad del Username si está cambiando
        if (!user.Username.Equals(dto.Username.Trim(), StringComparison.OrdinalIgnoreCase))
        {
            var existingUser = await _userRepository.GetByUsernameAsync(dto.Username.Trim());
            if (existingUser != null)
            {
                return Result<UserDto>.Failure("El nombre de usuario ya está registrado.");
            }
        }

        int? politicalPartyId = dto.Role == UserRole.Admin ? null : dto.PoliticalPartyId;

        if (dto.Role == UserRole.Leader)
        {
            if (!politicalPartyId.HasValue)
            {
                return Result<UserDto>.Failure("Debe seleccionar un partido político para el dirigente.");
            }

            var users = await _userRepository.GetAllAsync();
            bool partyAlreadyAssigned = users.Any(u => u.Role == UserRole.Leader && u.PoliticalPartyId == politicalPartyId && u.Id != id);
            if (partyAlreadyAssigned)
            {
                return Result<UserDto>.Failure("El partido político ya tiene un dirigente asignado.");
            }
        }

        // Cifrado de nueva contraseña si se proporciona
        if (!string.IsNullOrEmpty(dto.Password))
        {
            user.PasswordHash = _passwordHasher.HashPassword(dto.Password);
        }

        user.FirstName = dto.FirstName.Trim();
        user.LastName = dto.LastName.Trim();
        user.Email = dto.Email.Trim();
        user.Username = dto.Username.Trim();
        user.Role = dto.Role;
        user.PoliticalPartyId = politicalPartyId;
        user.IsActive = dto.IsActive;
        user.UpdatedAt = DateTime.UtcNow;

        await _userRepository.UpdateAsync(id, user);
        await _unitOfWork.SaveChangesAsync();

        var resultDto = new UserDto
        {
            Id = user.Id,
            FirstName = user.FirstName,
            LastName = user.LastName,
            Email = user.Email,
            Username = user.Username,
            Role = user.Role,
            PoliticalPartyId = user.PoliticalPartyId,
            IsActive = user.IsActive
        };

        return Result<UserDto>.Success(resultDto);
    }

    public async Task<Result> DeleteLogicalAsync(int id, int activeUserId)
    {
        var user = await _userRepository.GetByIdAsync(id);
        if (user == null)
        {
            return Result.Failure("El usuario no existe.");
        }

        // Si se intenta desactivar a sí mismo, bloquear
        if (id == activeUserId)
        {
            return Result.Failure("No puede desactivar su propio usuario.");
        }

        await _userRepository.DeleteLogicalAsync(id, user);
        await _unitOfWork.SaveChangesAsync();

        return Result.Success();
    }
}
