using Application.Dtos.Candidate;
using Application.Interfaces.Candidacies;
using Domain.Entities;
using Domain.Interfaces;
using Domain.Interfaces.Generic;
using Domain.Enums;

namespace Application.Services.Candidacies;

public class CandidateService : ICandidateService
{
    private readonly ICandidateRepository _candidateRepository;
    private readonly IElectionRepository _electionRepository;
    private readonly IVoteRepository _voteRepository;
    private readonly ICandidateOfficeAssignmentRepository _candidateOfficeAssignmentRepository;
    private readonly IPoliticalPartyRepository _politicalPartyRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IGenericRepository<ElectionCandidateParticipation> _electionCandidateParticipationRepository;

    public CandidateService(
        ICandidateRepository candidateRepository,
        IElectionRepository electionRepository,
        IVoteRepository voteRepository,
        ICandidateOfficeAssignmentRepository candidateOfficeAssignmentRepository,
        IPoliticalPartyRepository politicalPartyRepository,
        IGenericRepository<ElectionCandidateParticipation> electionCandidateParticipationRepository,
        IUnitOfWork unitOfWork)
    {
        _candidateRepository = candidateRepository;
        _electionRepository = electionRepository;
        _voteRepository = voteRepository;
        _candidateOfficeAssignmentRepository = candidateOfficeAssignmentRepository;
        _politicalPartyRepository = politicalPartyRepository;
        _electionCandidateParticipationRepository = electionCandidateParticipationRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<IReadOnlyList<CandidateDto>> GetCandidatesByPartyAsync(int partyId)
    {
        var candidates = await _candidateRepository.GetAllAsync();
        return candidates
            .Where(c => c.PoliticalPartyId == partyId)
            .Select(c => new CandidateDto
            {
                Id = c.Id,
                PoliticalPartyId = c.PoliticalPartyId,
                FirstName = c.FirstName,
                LastName = c.LastName,
                PhotoUrl = c.PhotoUrl,
                IsActive = c.IsActive,
                CreatedAt = c.CreatedAt,
                UpdatedAt = c.UpdatedAt
            })
            .ToList();
    }

    public async Task<Result<CandidateDto>> GetCandidateByIdAsync(int id, int partyId)
    {
        var candidate = await _candidateRepository.GetByIdAsync(id);
        if (candidate == null || candidate.PoliticalPartyId != partyId)
        {
            return Result<CandidateDto>.Failure("El candidato no existe o no pertenece a su partido.");
        }

        var dto = new CandidateDto
        {
            Id = candidate.Id,
            PoliticalPartyId = candidate.PoliticalPartyId,
            FirstName = candidate.FirstName,
            LastName = candidate.LastName,
            PhotoUrl = candidate.PhotoUrl,
            IsActive = candidate.IsActive,
            CreatedAt = candidate.CreatedAt,
            UpdatedAt = candidate.UpdatedAt
        };

        return Result<CandidateDto>.Success(dto);
    }

    public async Task<Result<CandidateDto>> CreateCandidateAsync(CreateCandidateDto dto, int partyId)
    {
        var activeElection = await _electionRepository.GetActiveElectionAsync();
        if (activeElection != null)
        {
            return Result<CandidateDto>.Failure("No se puede crear un candidato mientras exista una elección activa.");
        }

        var candidate = new Candidate
        {
            PoliticalPartyId = partyId,
            FirstName = dto.FirstName.Trim(),
            LastName = dto.LastName.Trim(),
            PhotoUrl = dto.PhotoUrl,
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        await _candidateRepository.AddAsync(candidate);
        await _unitOfWork.SaveChangesAsync();

        var resultDto = new CandidateDto
        {
            Id = candidate.Id,
            PoliticalPartyId = candidate.PoliticalPartyId,
            FirstName = candidate.FirstName,
            LastName = candidate.LastName,
            PhotoUrl = candidate.PhotoUrl,
            IsActive = candidate.IsActive,
            CreatedAt = candidate.CreatedAt,
            UpdatedAt = candidate.UpdatedAt
        };

        return Result<CandidateDto>.Success(resultDto);
    }

    public async Task<Result<CandidateDto>> UpdateCandidateAsync(int id, UpdateCandidateDto dto, int partyId)
    {
        var activeElection = await _electionRepository.GetActiveElectionAsync();
        if (activeElection != null)
        {
            return Result<CandidateDto>.Failure("No se puede editar un candidato mientras exista una elección activa.");
        }

        var candidate = await _candidateRepository.GetByIdAsync(id);
        if (candidate == null || candidate.PoliticalPartyId != partyId)
        {
            return Result<CandidateDto>.Failure("El candidato no existe o no pertenece a su partido.");
        }

        bool deactivating = candidate.IsActive && !dto.IsActive;
        if (deactivating)
        {
            var assignments = await _candidateOfficeAssignmentRepository.GetAllAsync();
            bool isAssigned = assignments.Any(a => a.CandidateId == id && a.IsActive);
            if (isAssigned)
            {
                return Result<CandidateDto>.Failure("No se puede desactivar este candidato porque está asignado a un puesto electivo.");
            }
        }

        bool activating = !candidate.IsActive && dto.IsActive;
        if (activating)
        {
            var party = await _politicalPartyRepository.GetByIdAsync(candidate.PoliticalPartyId);
            if (party == null || !party.IsActive)
            {
                return Result<CandidateDto>.Failure("No se puede activar este candidato porque su partido político se encuentra inactivo.");
            }
        }

        var participations = await _electionCandidateParticipationRepository.GetAllAsync();
        var electionIds = participations.Where(p => p.CandidateId == id).Select(p => p.ElectionId).ToHashSet();
        var elections = await _electionRepository.GetAllAsync();
        bool hasParticipated = elections.Any(e => electionIds.Contains(e.Id) &&
            (e.Status == ElectionStatus.Active || e.Status == ElectionStatus.Finished));
        if (!hasParticipated)
        {
            var votes = await _voteRepository.GetAllAsync();
            hasParticipated = votes.Any(v => v.CandidateId == id);
        }
        if (hasParticipated)
        {
            bool hasMainFieldChanges = !candidate.FirstName.Equals(dto.FirstName.Trim(), StringComparison.OrdinalIgnoreCase) ||
                                        !candidate.LastName.Equals(dto.LastName.Trim(), StringComparison.OrdinalIgnoreCase) ||
                                        !string.Equals(candidate.PhotoUrl, dto.PhotoUrl, StringComparison.OrdinalIgnoreCase);

            if (hasMainFieldChanges)
            {
                return Result<CandidateDto>.Failure("No se pueden modificar los datos principales de este candidato porque ya participó en una elección.");
            }
        }

        candidate.FirstName = dto.FirstName.Trim();
        candidate.LastName = dto.LastName.Trim();
        candidate.PhotoUrl = dto.PhotoUrl;
        candidate.IsActive = dto.IsActive;
        candidate.UpdatedAt = DateTime.UtcNow;

        await _candidateRepository.UpdateAsync(id, candidate);
        await _unitOfWork.SaveChangesAsync();

        var resultDto = new CandidateDto
        {
            Id = candidate.Id,
            PoliticalPartyId = candidate.PoliticalPartyId,
            FirstName = candidate.FirstName,
            LastName = candidate.LastName,
            PhotoUrl = candidate.PhotoUrl,
            IsActive = candidate.IsActive,
            CreatedAt = candidate.CreatedAt,
            UpdatedAt = candidate.UpdatedAt
        };

        return Result<CandidateDto>.Success(resultDto);
    }

    public async Task<Result> DeleteLogicalAsync(int id, int partyId)
    {
        var activeElection = await _electionRepository.GetActiveElectionAsync();
        if (activeElection != null)
        {
            return Result.Failure("No se pueden modificar candidatos mientras exista una elección activa.");
        }

        var candidate = await _candidateRepository.GetByIdAsync(id);
        if (candidate == null || candidate.PoliticalPartyId != partyId)
        {
            return Result.Failure("El candidato no existe o no pertenece a su partido.");
        }

        var assignments = await _candidateOfficeAssignmentRepository.GetAllAsync();
        bool isAssigned = assignments.Any(a => a.CandidateId == id && a.IsActive);
        if (isAssigned)
        {
            return Result.Failure("No se puede desactivar este candidato porque está asignado a un puesto electivo.");
        }

        await _candidateRepository.DeleteLogicalAsync(id, candidate);
        await _unitOfWork.SaveChangesAsync();

        return Result.Success();
    }
}
