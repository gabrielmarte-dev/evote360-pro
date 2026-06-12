using Application.Dtos.Candidate;
using Application.Interfaces;
using Domain.Entities;
using Domain.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Application.Services;

public class CandidateService : ICandidateService
{
    private readonly ICandidateRepository _candidateRepository;
    private readonly IElectionRepository _electionRepository;
    private readonly IVoteRepository _voteRepository;
    private readonly IUnitOfWork _unitOfWork;

    public CandidateService(
        ICandidateRepository candidateRepository,
        IElectionRepository electionRepository,
        IVoteRepository voteRepository,
        IUnitOfWork unitOfWork)
    {
        _candidateRepository = candidateRepository;
        _electionRepository = electionRepository;
        _voteRepository = voteRepository;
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
        var candidate = await _candidateRepository.GetByIdAsync(id);
        if (candidate == null || candidate.PoliticalPartyId != partyId)
        {
            return Result<CandidateDto>.Failure("El candidato no existe o no pertenece a su partido.");
        }

        // Validar si la elección está activa o si el candidato tiene votos
        var activeElection = await _electionRepository.GetActiveElectionAsync();
        bool hasActiveElection = activeElection != null;

        var votes = await _voteRepository.GetAllAsync();
        bool hasVotes = votes.Any(v => v.CandidateId == id);

        if (hasActiveElection || hasVotes)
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
        var candidate = await _candidateRepository.GetByIdAsync(id);
        if (candidate == null || candidate.PoliticalPartyId != partyId)
        {
            return Result.Failure("El candidato no existe o no pertenece a su partido.");
        }

        await _candidateRepository.DeleteLogicalAsync(id, candidate);
        await _unitOfWork.SaveChangesAsync();

        return Result.Success();
    }
}
