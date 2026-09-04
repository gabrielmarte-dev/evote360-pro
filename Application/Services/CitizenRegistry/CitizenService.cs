using Application.Dtos.Citizen;
using Application.Interfaces.CitizenRegistry;
using Domain.Entities;
using Domain.Interfaces;

namespace Application.Services.CitizenRegistry;

public class CitizenService : ICitizenService
{
    private readonly ICitizenRepository _citizenRepository;
    private readonly IElectionParticipationRepository _electionParticipationRepository;
    private readonly IElectionRepository _electionRepository;
    private readonly IUnitOfWork _unitOfWork;

    public CitizenService(
        ICitizenRepository citizenRepository,
        IElectionParticipationRepository electionParticipationRepository,
        IElectionRepository electionRepository,
        IUnitOfWork unitOfWork)
    {
        _citizenRepository = citizenRepository;
        _electionParticipationRepository = electionParticipationRepository;
        _electionRepository = electionRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<IReadOnlyList<CitizenDto>> GetAllCitizensAsync()
    {
        var citizens = await _citizenRepository.GetAllAsync();
        return citizens.Select(c => new CitizenDto
        {
            Id = c.Id,
            FirstName = c.FirstName,
            LastName = c.LastName,
            Email = c.Email,
            IdentityDocumentNumber = c.IdentityDocumentNumber,
            IsActive = c.IsActive,
            CreatedAt = c.CreatedAt,
            UpdatedAt = c.UpdatedAt
        }).ToList();
    }

    public async Task<Result<CitizenDto>> GetCitizenByIdAsync(int id)
    {
        var citizen = await _citizenRepository.GetByIdAsync(id);
        if (citizen == null)
        {
            return Result<CitizenDto>.Failure("El ciudadano no existe.");
        }

        var dto = new CitizenDto
        {
            Id = citizen.Id,
            FirstName = citizen.FirstName,
            LastName = citizen.LastName,
            Email = citizen.Email,
            IdentityDocumentNumber = citizen.IdentityDocumentNumber,
            IsActive = citizen.IsActive,
            CreatedAt = citizen.CreatedAt,
            UpdatedAt = citizen.UpdatedAt
        };

        return Result<CitizenDto>.Success(dto);
    }

    public async Task<Result<CitizenDto>> CreateCitizenAsync(CreateCitizenDto dto)
    {
        var activeElection = await _electionRepository.GetActiveElectionAsync();
        if (activeElection != null)
        {
            return Result<CitizenDto>.Failure("No se puede crear un ciudadano mientras exista una elección activa.");
        }

        var existingDoc = await _citizenRepository.GetByIdentDocumentAsync(dto.IdentityDocumentNumber.Trim());
        if (existingDoc != null)
        {
            return Result<CitizenDto>.Failure("Ya existe un ciudadano registrado con este número de documento de identidad.");
        }

        var citizens = await _citizenRepository.GetAllAsync();
        bool emailExists = citizens.Any(c => c.Email.Trim().Equals(dto.Email.Trim(), StringComparison.OrdinalIgnoreCase));
        if (emailExists)
        {
            return Result<CitizenDto>.Failure("Ya existe un ciudadano registrado con este correo electrónico.");
        }

        var citizen = new Citizen
        {
            FirstName = dto.FirstName.Trim(),
            LastName = dto.LastName.Trim(),
            Email = dto.Email.Trim(),
            IdentityDocumentNumber = dto.IdentityDocumentNumber.Trim(),
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        await _citizenRepository.AddAsync(citizen);
        await _unitOfWork.SaveChangesAsync();

        var resultDto = new CitizenDto
        {
            Id = citizen.Id,
            FirstName = citizen.FirstName,
            LastName = citizen.LastName,
            Email = citizen.Email,
            IdentityDocumentNumber = citizen.IdentityDocumentNumber,
            IsActive = citizen.IsActive,
            CreatedAt = citizen.CreatedAt,
            UpdatedAt = citizen.UpdatedAt
        };

        return Result<CitizenDto>.Success(resultDto);
    }

    public async Task<Result<CitizenDto>> UpdateCitizenAsync(int id, UpdateCitizenDto dto)
    {
        var activeElection = await _electionRepository.GetActiveElectionAsync();
        if (activeElection != null)
        {
            return Result<CitizenDto>.Failure("No se puede editar un ciudadano mientras exista una elección activa.");
        }

        var citizen = await _citizenRepository.GetByIdAsync(id);
        if (citizen == null)
        {
            return Result<CitizenDto>.Failure("El ciudadano no existe.");
        }

        bool docChanging = !citizen.IdentityDocumentNumber.Equals(dto.IdentityDocumentNumber.Trim());
        if (docChanging)
        {
            var participations = await _electionParticipationRepository.GetAllAsync();
            bool hasParticipated = participations.Any(p => p.CitizenId == id && p.VotingCompleted);
            if (hasParticipated)
            {
                return Result<CitizenDto>.Failure("No se puede modificar el número de documento de identidad de este ciudadano porque ya participó en una elección.");
            }

            var existingDoc = await _citizenRepository.GetByIdentDocumentAsync(dto.IdentityDocumentNumber.Trim());
            if (existingDoc != null && existingDoc.Id != id)
            {
                return Result<CitizenDto>.Failure("Ya existe un ciudadano registrado con este número de documento de identidad.");
            }
        }

        bool emailChanging = !citizen.Email.Equals(dto.Email.Trim(), StringComparison.OrdinalIgnoreCase);
        if (emailChanging)
        {
            var citizens = await _citizenRepository.GetAllAsync();
            bool emailExists = citizens.Any(c => c.Id != id && c.Email.Trim().Equals(dto.Email.Trim(), StringComparison.OrdinalIgnoreCase));
            if (emailExists)
            {
                return Result<CitizenDto>.Failure("Ya existe un ciudadano registrado con este correo electrónico.");
            }
        }

        citizen.FirstName = dto.FirstName.Trim();
        citizen.LastName = dto.LastName.Trim();
        citizen.Email = dto.Email.Trim();
        citizen.IdentityDocumentNumber = dto.IdentityDocumentNumber.Trim();
        citizen.IsActive = dto.IsActive;
        citizen.UpdatedAt = DateTime.UtcNow;

        await _citizenRepository.UpdateAsync(id, citizen);
        await _unitOfWork.SaveChangesAsync();

        var resultDto = new CitizenDto
        {
            Id = citizen.Id,
            FirstName = citizen.FirstName,
            LastName = citizen.LastName,
            Email = citizen.Email,
            IdentityDocumentNumber = citizen.IdentityDocumentNumber,
            IsActive = citizen.IsActive,
            CreatedAt = citizen.CreatedAt,
            UpdatedAt = citizen.UpdatedAt
        };

        return Result<CitizenDto>.Success(resultDto);
    }

    public async Task<Result> DeleteLogicalAsync(int id)
    {
        var activeElection = await _electionRepository.GetActiveElectionAsync();
        if (activeElection != null)
        {
            return Result.Failure("No se pueden modificar ciudadanos mientras exista una elección activa.");
        }

        var citizen = await _citizenRepository.GetByIdAsync(id);
        if (citizen == null)
        {
            return Result.Failure("El ciudadano no existe.");
        }

        await _citizenRepository.DeleteLogicalAsync(id, citizen);
        await _unitOfWork.SaveChangesAsync();

        return Result.Success();
    }
}
