using Application.Dtos.PoliticalParty;
using Application.Interfaces.PoliticalOrganizations;
using Domain.Entities;
using Domain.Enums;
using Domain.Interfaces;
using Domain.Interfaces.Generic;

namespace Application.Services.PoliticalOrganizations;

public class PoliticalPartyService : IPoliticalPartyService
{
    private readonly IPoliticalPartyRepository _politicalPartyRepository;
    private readonly ICandidateRepository _candidateRepository;
    private readonly IVoteRepository _voteRepository;
    private readonly IElectionRepository _electionRepository;
    private readonly IUserRepository _userRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IGenericRepository<ElectionPartyParticipation> _electionPartyParticipationRepository;

    public PoliticalPartyService(
        IPoliticalPartyRepository politicalPartyRepository,
        ICandidateRepository candidateRepository,
        IVoteRepository voteRepository,
        IElectionRepository electionRepository,
        IUserRepository userRepository,
        IGenericRepository<ElectionPartyParticipation> electionPartyParticipationRepository,
        IUnitOfWork unitOfWork)
    {
        _politicalPartyRepository = politicalPartyRepository;
        _candidateRepository = candidateRepository;
        _voteRepository = voteRepository;
        _electionRepository = electionRepository;
        _userRepository = userRepository;
        _electionPartyParticipationRepository = electionPartyParticipationRepository;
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
        var activeElection = await _electionRepository.GetActiveElectionAsync();
        if (activeElection != null)
        {
            return Result<PoliticalPartyDto>.Failure("No se puede crear un partido político mientras exista una elección activa.");
        }

        var parties = await _politicalPartyRepository.GetAllAsync();

        string normalizedAcronym = dto.Acronym.Trim().ToUpper();

        bool acronymExists = parties.Any(p => p.Acronym.Equals(normalizedAcronym, StringComparison.OrdinalIgnoreCase));
        if (acronymExists)
        {
            return Result<PoliticalPartyDto>.Failure("Ya existe un partido político registrado con estas siglas.");
        }

        bool nameExists = parties.Any(p => p.Name.Trim().Equals(dto.Name.Trim(), StringComparison.OrdinalIgnoreCase));
        if (nameExists)
        {
            return Result<PoliticalPartyDto>.Failure("Ya existe un partido político registrado con este nombre.");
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
        var activeElection = await _electionRepository.GetActiveElectionAsync();
        if (activeElection != null)
        {
            return Result<PoliticalPartyDto>.Failure("No se puede editar un partido político mientras exista una elección activa.");
        }

        var party = await _politicalPartyRepository.GetByIdAsync(id);
        if (party == null)
        {
            return Result<PoliticalPartyDto>.Failure("El partido político no existe.");
        }

        string normalizedAcronym = dto.Acronym.Trim().ToUpper();

        var participations = await _electionPartyParticipationRepository.GetAllAsync();
        var electionIds = participations.Where(p => p.PoliticalPartyId == id).Select(p => p.ElectionId).ToHashSet();
        var elections = await _electionRepository.GetAllAsync();
        bool hasParticipated = elections.Any(e => electionIds.Contains(e.Id) &&
            (e.Status == ElectionStatus.Active || e.Status == ElectionStatus.Finished));
        if (!hasParticipated)
        {
            var votes = await _voteRepository.GetAllAsync();
            hasParticipated = votes.Any(v => v.PoliticalPartyId == id);
        }
        if (hasParticipated)
        {
            if (!party.Name.Equals(dto.Name.Trim(), StringComparison.OrdinalIgnoreCase))
            {
                return Result<PoliticalPartyDto>.Failure("No se puede modificar el nombre de este partido político porque ya participó en una elección.");
            }
            if (!party.Acronym.Equals(normalizedAcronym, StringComparison.OrdinalIgnoreCase))
            {
                return Result<PoliticalPartyDto>.Failure("No se pueden modificar las siglas de este partido político porque ya participó en una elección.");
            }
            if (!string.Equals(party.LogoUrl, dto.LogoUrl, StringComparison.OrdinalIgnoreCase))
            {
                return Result<PoliticalPartyDto>.Failure("No se puede modificar el logo de este partido político porque ya participó en una elección.");
            }
        }

        bool acronymChanging = !party.Acronym.Equals(normalizedAcronym, StringComparison.OrdinalIgnoreCase);
        var parties = await _politicalPartyRepository.GetAllAsync();
        if (acronymChanging)
        {
            bool acronymExists = parties.Any(p => p.Id != id && p.Acronym.Equals(normalizedAcronym, StringComparison.OrdinalIgnoreCase));
            if (acronymExists)
            {
                return Result<PoliticalPartyDto>.Failure("Ya existe un partido político registrado con estas siglas.");
            }
        }

        bool nameChanging = !party.Name.Equals(dto.Name.Trim(), StringComparison.OrdinalIgnoreCase);
        if (nameChanging)
        {
            bool nameExists = parties.Any(p => p.Id != id && p.Name.Trim().Equals(dto.Name.Trim(), StringComparison.OrdinalIgnoreCase));
            if (nameExists)
            {
                return Result<PoliticalPartyDto>.Failure("Ya existe un partido político registrado con este nombre.");
            }
        }

        bool deactivating = party.IsActive && !dto.IsActive;
        if (deactivating)
        {
            var candidates = await _candidateRepository.GetAllAsync();
            bool hasActiveCandidates = candidates.Any(c => c.PoliticalPartyId == id && c.IsActive);
            if (hasActiveCandidates)
            {
                return Result<PoliticalPartyDto>.Failure("No se puede desactivar este partido político porque tiene candidatos activos registrados.");
            }

            var users = await _userRepository.GetAllAsync();
            bool hasActiveLeader = users.Any(u => u.Role == UserRole.Leader && u.PoliticalPartyId == id && u.IsActive);
            if (hasActiveLeader)
            {
                return Result<PoliticalPartyDto>.Failure("No se puede desactivar este partido político porque tiene un dirigente político asignado.");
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
        var activeElection = await _electionRepository.GetActiveElectionAsync();
        if (activeElection != null)
        {
            return Result.Failure("No se pueden modificar partidos políticos mientras exista una elección activa.");
        }

        var party = await _politicalPartyRepository.GetByIdAsync(id);
        if (party == null)
        {
            return Result.Failure("El partido político no existe.");
        }

        var candidates = await _candidateRepository.GetAllAsync();
        bool hasActiveCandidates = candidates.Any(c => c.PoliticalPartyId == id && c.IsActive);
        if (hasActiveCandidates)
        {
            return Result.Failure("No se puede desactivar este partido político porque tiene candidatos activos registrados.");
        }

        var users = await _userRepository.GetAllAsync();
        bool hasActiveLeader = users.Any(u => u.Role == UserRole.Leader && u.PoliticalPartyId == id && u.IsActive);
        if (hasActiveLeader)
        {
            return Result.Failure("No se puede desactivar este partido político porque tiene un dirigente político asignado.");
        }

        await _politicalPartyRepository.DeleteLogicalAsync(id, party);
        await _unitOfWork.SaveChangesAsync();

        return Result.Success();
    }
}
