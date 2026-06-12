using Application.Dtos.PoliticalParty;
using Application.Interfaces;
using Domain.Entities;
using Domain.Interfaces;

namespace Application.Services;

public class PoliticalPartyService : IPoliticalPartyService
{
    private readonly IPoliticalPartyRepository _politicalPartyRepository;
    private readonly ICandidateRepository _candidateRepository;
    private readonly IVoteRepository _voteRepository;
    private readonly IElectionRepository _electionRepository;
    private readonly IUnitOfWork _unitOfWork;

    public PoliticalPartyService(
        IPoliticalPartyRepository politicalPartyRepository,
        ICandidateRepository candidateRepository,
        IVoteRepository voteRepository,
        IElectionRepository electionRepository,
        IUnitOfWork unitOfWork)
    {
        _politicalPartyRepository = politicalPartyRepository;
        _candidateRepository = candidateRepository;
        _voteRepository = voteRepository;
        _electionRepository = electionRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<IReadOnlyList<PoliticalPartyDto>> GetAllPartiesAsync()
    {
        var parties = await _politicalPartyRepository.GetAllAsync();
        return parties.Select(p => new PoliticalPartyDto
        {
            Id = p.Id,
            Name = p.Name,
            Description = p.Description,
            Acronym = p.Acronym,
            LogoUrl = p.LogoUrl,
            IsActive = p.IsActive,
            CreatedAt = p.CreatedAt,
            UpdatedAt = p.UpdatedAt
        }).ToList();
    }

    public async Task<Result<PoliticalPartyDto>> GetPartyByIdAsync(int id)
    {
        var party = await _politicalPartyRepository.GetByIdAsync(id);
        if (party == null)
        {
            return Result<PoliticalPartyDto>.Failure("El partido político no existe.");
        }

        var dto = new PoliticalPartyDto
        {
            Id = party.Id,
            Name = party.Name,
            Description = party.Description,
            Acronym = party.Acronym,
            LogoUrl = party.LogoUrl,
            IsActive = party.IsActive,
            CreatedAt = party.CreatedAt,
            UpdatedAt = party.UpdatedAt
        };

        return Result<PoliticalPartyDto>.Success(dto);
    }

    public async Task<Result<PoliticalPartyDto>> CreatePartyAsync(CreatePoliticalPartyDto dto)
    {
        var parties = await _politicalPartyRepository.GetAllAsync();

        string normalizedAcronym = dto.Acronym.Trim().ToUpper();

        // Validar unicidad de siglas activas
        bool acronymExists = parties.Any(p => p.IsActive && p.Acronym.Equals(normalizedAcronym, StringComparison.OrdinalIgnoreCase));
        if (acronymExists)
        {
            return Result<PoliticalPartyDto>.Failure("Ya existe un partido político activo con estas siglas.");
        }

        // Validar unicidad de nombre activo
        bool nameExists = parties.Any(p => p.IsActive && p.Name.Trim().Equals(dto.Name.Trim(), StringComparison.OrdinalIgnoreCase));
        if (nameExists)
        {
            return Result<PoliticalPartyDto>.Failure("Ya existe un partido político activo con este nombre.");
        }

        var party = new PoliticalParty
        {
            Name = dto.Name.Trim(),
            Description = dto.Description.Trim(),
            Acronym = normalizedAcronym,
            LogoUrl = dto.LogoUrl,
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        await _politicalPartyRepository.AddAsync(party);
        await _unitOfWork.SaveChangesAsync();

        var resultDto = new PoliticalPartyDto
        {
            Id = party.Id,
            Name = party.Name,
            Description = party.Description,
            Acronym = party.Acronym,
            LogoUrl = party.LogoUrl,
            IsActive = party.IsActive,
            CreatedAt = party.CreatedAt,
            UpdatedAt = party.UpdatedAt
        };

        return Result<PoliticalPartyDto>.Success(resultDto);
    }

    public async Task<Result<PoliticalPartyDto>> UpdatePartyAsync(int id, UpdatePoliticalPartyDto dto)
    {
        var party = await _politicalPartyRepository.GetByIdAsync(id);
        if (party == null)
        {
            return Result<PoliticalPartyDto>.Failure("El partido político no existe.");
        }

        string normalizedAcronym = dto.Acronym.Trim().ToUpper();

        // Validar cambios en campos principales si el partido tiene votos o hay una elección activa
        bool hasMainFieldChanges = !party.Name.Equals(dto.Name.Trim(), StringComparison.OrdinalIgnoreCase) ||
                                    !party.Acronym.Equals(normalizedAcronym, StringComparison.OrdinalIgnoreCase) ||
                                    !string.Equals(party.LogoUrl, dto.LogoUrl, StringComparison.OrdinalIgnoreCase);

        if (hasMainFieldChanges)
        {
            var activeElection = await _electionRepository.GetActiveElectionAsync();
            if (activeElection != null)
            {
                return Result<PoliticalPartyDto>.Failure("No se pueden modificar los datos principales de este partido político porque ya participó en una elección o hay una elección activa.");
            }

            var votes = await _voteRepository.GetAllAsync();
            bool hasVotes = votes.Any(v => v.PoliticalPartyId == id);
            if (hasVotes)
            {
                return Result<PoliticalPartyDto>.Failure("No se pueden modificar los datos principales de este partido político porque ya participó en una elección.");
            }
        }

        // Validar unicidad de siglas si están cambiando
        bool acronymChanging = !party.Acronym.Equals(normalizedAcronym, StringComparison.OrdinalIgnoreCase);
        if (acronymChanging)
        {
            var parties = await _politicalPartyRepository.GetAllAsync();
            bool acronymExists = parties.Any(p => p.Id != id && p.IsActive && p.Acronym.Equals(normalizedAcronym, StringComparison.OrdinalIgnoreCase));
            if (acronymExists)
            {
                return Result<PoliticalPartyDto>.Failure("Ya existe un partido político activo con estas siglas.");
            }
        }

        // Validar unicidad de nombre si está cambiando
        bool nameChanging = !party.Name.Equals(dto.Name.Trim(), StringComparison.OrdinalIgnoreCase);
        if (nameChanging)
        {
            var parties = await _politicalPartyRepository.GetAllAsync();
            bool nameExists = parties.Any(p => p.Id != id && p.IsActive && p.Name.Trim().Equals(dto.Name.Trim(), StringComparison.OrdinalIgnoreCase));
            if (nameExists)
            {
                return Result<PoliticalPartyDto>.Failure("Ya existe un partido político activo con este nombre.");
            }
        }

        // Si se intenta desactivar, validar que no tenga candidatos activos asignados
        bool deactivating = party.IsActive && !dto.IsActive;
        if (deactivating)
        {
            var candidates = await _candidateRepository.GetAllAsync();
            bool hasActiveCandidates = candidates.Any(c => c.PoliticalPartyId == id && c.IsActive);
            if (hasActiveCandidates)
            {
                return Result<PoliticalPartyDto>.Failure("No se puede desactivar este partido político porque tiene candidatos activos registrados.");
            }
        }

        party.Name = dto.Name.Trim();
        party.Description = dto.Description.Trim();
        party.Acronym = normalizedAcronym;
        party.LogoUrl = dto.LogoUrl;
        party.IsActive = dto.IsActive;
        party.UpdatedAt = DateTime.UtcNow;

        await _politicalPartyRepository.UpdateAsync(id, party);
        await _unitOfWork.SaveChangesAsync();

        var resultDto = new PoliticalPartyDto
        {
            Id = party.Id,
            Name = party.Name,
            Description = party.Description,
            Acronym = party.Acronym,
            LogoUrl = party.LogoUrl,
            IsActive = party.IsActive,
            CreatedAt = party.CreatedAt,
            UpdatedAt = party.UpdatedAt
        };

        return Result<PoliticalPartyDto>.Success(resultDto);
    }

    public async Task<Result> DeleteLogicalAsync(int id)
    {
        var party = await _politicalPartyRepository.GetByIdAsync(id);
        if (party == null)
        {
            return Result.Failure("El partido político no existe.");
        }

        // Validar que el partido no tenga candidatos activos asignados
        var candidates = await _candidateRepository.GetAllAsync();
        bool hasActiveCandidates = candidates.Any(c => c.PoliticalPartyId == id && c.IsActive);
        if (hasActiveCandidates)
        {
            return Result.Failure("No se puede desactivar este partido político porque tiene candidatos activos registrados.");
        }

        await _politicalPartyRepository.DeleteLogicalAsync(id, party);
        await _unitOfWork.SaveChangesAsync();

        return Result.Success();
    }
}
