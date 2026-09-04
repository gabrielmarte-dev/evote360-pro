using Application.Dtos.User;
using Domain.Interfaces;
using Domain.Enums;
using Application.Interfaces.IdentityAndAccess;

namespace Application.Services.IdentityAndAccess;

public class UserService : IUserService
{
    private readonly IUserRepository _userRepository;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IPoliticalPartyRepository _politicalPartyRepository;
    private readonly IElectionRepository _electionRepository;
    private readonly IUnitOfWork _unitOfWork;

    public UserService(
        IUserRepository userRepository,
        IPasswordHasher passwordHasher,
        IPoliticalPartyRepository politicalPartyRepository,
        IElectionRepository electionRepository,
        IUnitOfWork unitOfWork)
    {
        _userRepository = userRepository;
        _passwordHasher = passwordHasher;
        _politicalPartyRepository = politicalPartyRepository;
        _electionRepository = electionRepository;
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
                return Result<UserDto>.Failure(
                    "No tiene un partido político asignado, por lo tanto no puede iniciar sesión. Por favor, póngase en contacto con un administrador.");
            }

            var party = await _politicalPartyRepository.GetByIdAsync(user.PoliticalPartyId.Value);
            if (party == null || !party.IsActive)
            {
                return Result<UserDto>.Failure(
                    "El partido político asignado está inactivo, por lo tanto no puede iniciar sesión. Por favor, póngase en contacto con un administrador.");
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

    private bool ValidatePasswordPolicy(string password)
    {
        if (string.IsNullOrEmpty(password) || password.Length < 8)
            return false;

        bool hasLetter = password.Any(char.IsLetter);
        bool hasNumber = password.Any(char.IsDigit);

        return hasLetter && hasNumber;
    }

    public async Task<Result<UserDto>> CreateUserAsync(CreateUserDto dto)
    {
        var activeElection = await _electionRepository.GetActiveElectionAsync();
        if (activeElection != null)
        {
            return Result<UserDto>.Failure("No se pueden modificar usuarios mientras exista una elección activa.");
        }

        // Validar unicidad del Username (case-insensitive)
        var existingUser = await _userRepository.GetByUsernameAsync(dto.Username.Trim());
        if (existingUser != null)
        {
            return Result<UserDto>.Failure("Ya existe un usuario registrado con este nombre de usuario.");
        }

        // Validar unicidad del Email (case-insensitive)
        var allUsers = await _userRepository.GetAllAsync();
        bool emailExists = allUsers.Any(u => u.Email.Trim().Equals(dto.Email.Trim(), StringComparison.OrdinalIgnoreCase));
        if (emailExists)
        {
            return Result<UserDto>.Failure("Ya existe un usuario registrado con este correo electrónico.");
        }

        if (dto.Password != dto.ConfirmPassword)
        {
            return Result<UserDto>.Failure("La contraseña y la confirmación de contraseña no coinciden.");
        }

        if (!ValidatePasswordPolicy(dto.Password))
        {
            return Result<UserDto>.Failure("La contraseña debe tener al menos 8 caracteres, incluir al menos una letra y al menos un número.");
        }

        int? politicalPartyId = dto.Role == UserRole.Admin ? null : dto.PoliticalPartyId;

        if (dto.Role == UserRole.Leader)
        {
            if (politicalPartyId.HasValue)
            {
                bool partyAlreadyAssigned = allUsers.Any(u => u.Role == UserRole.Leader && u.PoliticalPartyId == politicalPartyId);
                if (partyAlreadyAssigned)
                {
                    return Result<UserDto>.Failure("El partido político ya tiene un dirigente asignado.");
                }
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
        var activeElection = await _electionRepository.GetActiveElectionAsync();
        if (activeElection != null)
        {
            return Result<UserDto>.Failure("No se pueden modificar usuarios mientras exista una elección activa.");
        }

        var user = await _userRepository.GetByIdAsync(id);
        if (user == null)
        {
            return Result<UserDto>.Failure("El usuario no existe.");
        }

        if (!string.IsNullOrEmpty(dto.Password))
        {
            if (dto.Password != dto.ConfirmPassword)
            {
                return Result<UserDto>.Failure("La contraseña y la confirmación de contraseña no coinciden.");
            }
            if (!ValidatePasswordPolicy(dto.Password))
            {
                return Result<UserDto>.Failure("La contraseña debe tener al menos 8 caracteres, incluir al menos una letra y al menos un número.");
            }
        }

        // Si se intenta desactivar a sí mismo, o cambiar su propio rol, bloquear
        bool isDeactivatingSelf = id == activeUserId && !dto.IsActive && user.IsActive;
        bool isRoleChangingSelf = id == activeUserId && user.Role != dto.Role;
        if (isDeactivatingSelf || isRoleChangingSelf)
        {
            return Result<UserDto>.Failure("No puede cambiar su propio rol ni desactivar su propio usuario mientras está autenticado.");
        }

        // Validar si es el único Administrador activo y se intenta desactivar o cambiar de rol
        bool isCurrentlyActiveAdmin = user.Role == UserRole.Admin && user.IsActive;
        bool willNotBeActiveAdmin = dto.Role != UserRole.Admin || !dto.IsActive;
        if (isCurrentlyActiveAdmin && willNotBeActiveAdmin)
        {
            var allUsers = await _userRepository.GetAllAsync();
            int activeAdminsCount = allUsers.Count(u => u.Role == UserRole.Admin && u.IsActive);
            if (activeAdminsCount <= 1)
            {
                return Result<UserDto>.Failure("No se puede modificar este usuario porque es el único administrador activo del sistema.");
            }
        }

        // Validar unicidad del Username si está cambiando
        if (!user.Username.Equals(dto.Username.Trim(), StringComparison.OrdinalIgnoreCase))
        {
            var existingUser = await _userRepository.GetByUsernameAsync(dto.Username.Trim());
            if (existingUser != null)
            {
                return Result<UserDto>.Failure("Ya existe un usuario registrado con este nombre de usuario.");
            }
        }

        // Validar unicidad del Email si está cambiando
        if (!user.Email.Equals(dto.Email.Trim(), StringComparison.OrdinalIgnoreCase))
        {
            var allUsers = await _userRepository.GetAllAsync();
            bool emailExists = allUsers.Any(u => u.Id != id && u.Email.Trim().Equals(dto.Email.Trim(), StringComparison.OrdinalIgnoreCase));
            if (emailExists)
            {
                return Result<UserDto>.Failure("Ya existe un usuario registrado con este correo electrónico.");
            }
        }

        // Si el usuario es Dirigente con partido asignado, no se puede cambiar su rol a Administrador
        bool isRoleChangingToAdmin = user.Role == UserRole.Leader && dto.Role == UserRole.Admin;
        if (isRoleChangingToAdmin && user.PoliticalPartyId.HasValue)
        {
            return Result<UserDto>.Failure("No se puede cambiar el rol de este usuario porque tiene un partido político asignado como dirigente.");
        }

        int? politicalPartyId = dto.Role == UserRole.Admin ? null : dto.PoliticalPartyId;

        if (dto.Role == UserRole.Leader)
        {
            if (politicalPartyId.HasValue)
            {
                var allUsers = await _userRepository.GetAllAsync();
                bool partyAlreadyAssigned = allUsers.Any(u =>
                    u.Role == UserRole.Leader && u.PoliticalPartyId == politicalPartyId && u.Id != id);
                if (partyAlreadyAssigned)
                {
                    return Result<UserDto>.Failure("El partido político ya tiene un dirigente asignado.");
                }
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
        var activeElection = await _electionRepository.GetActiveElectionAsync();
        if (activeElection != null)
        {
            return Result.Failure("No se pueden modificar usuarios mientras exista una elección activa.");
        }

        var user = await _userRepository.GetByIdAsync(id);
        if (user == null)
        {
            return Result.Failure("El usuario no existe.");
        }

        // Si se intenta desactivar a sí mismo, bloquear
        if (id == activeUserId)
        {
            return Result.Failure("No puede desactivar su propio usuario mientras está autenticado.");
        }

        // Validar si es el único Administrador activo y se intenta desactivar
        if (user.Role == UserRole.Admin && user.IsActive)
        {
            var allUsers = await _userRepository.GetAllAsync();
            int activeAdminsCount = allUsers.Count(u => u.Role == UserRole.Admin && u.IsActive);
            if (activeAdminsCount <= 1)
            {
                return Result.Failure("No se puede desactivar este usuario porque es el único administrador activo del sistema.");
            }
        }

        await _userRepository.DeleteLogicalAsync(id, user);
        await _unitOfWork.SaveChangesAsync();

        return Result.Success();
    }

}
