using Application.Dtos.Election;
using Application.Interfaces.Elections;
using Application.ViewModels.Elecciones;
using Domain.Entities;
using Domain.Enums;
using Domain.Interfaces;
using Domain.Interfaces.Generic;

namespace Application.Services.Elections;

public class ElectionService : IElectionService
{
    private readonly IElectionRepository _electionRepository;
    private readonly IElectiveOfficeRepository _electiveOfficeRepository;
    private readonly IPoliticalPartyRepository _politicalPartyRepository;
    private readonly ICandidateOfficeAssignmentRepository _candidateOfficeAssignmentRepository;
    private readonly IVoteRepository _voteRepository;
    private readonly ICandidateRepository _candidateRepository;
    private readonly IPoliticalAllianceRepository _politicalAllianceRepository;
    private readonly IGenericRepository<ElectionOfficeParticipation> _electionOfficeParticipationRepository;
    private readonly IGenericRepository<ElectionPartyParticipation> _electionPartyParticipationRepository;
    private readonly IGenericRepository<ElectionCandidateParticipation> _electionCandidateParticipationRepository;
    private readonly IUnitOfWork _unitOfWork;

    public ElectionService(
        IElectionRepository electionRepository,
        IElectiveOfficeRepository electiveOfficeRepository,
        IPoliticalPartyRepository politicalPartyRepository,
        ICandidateOfficeAssignmentRepository candidateOfficeAssignmentRepository,
        IVoteRepository voteRepository,
        ICandidateRepository candidateRepository,
        IPoliticalAllianceRepository politicalAllianceRepository,
        IGenericRepository<ElectionOfficeParticipation> electionOfficeParticipationRepository,
        IGenericRepository<ElectionPartyParticipation> electionPartyParticipationRepository,
        IGenericRepository<ElectionCandidateParticipation> electionCandidateParticipationRepository,
        IUnitOfWork unitOfWork)
    {
        _electionRepository = electionRepository;
        _electiveOfficeRepository = electiveOfficeRepository;
        _politicalPartyRepository = politicalPartyRepository;
        _candidateOfficeAssignmentRepository = candidateOfficeAssignmentRepository;
        _voteRepository = voteRepository;
        _candidateRepository = candidateRepository;
        _politicalAllianceRepository = politicalAllianceRepository;
        _electionOfficeParticipationRepository = electionOfficeParticipationRepository;
        _electionPartyParticipationRepository = electionPartyParticipationRepository;
        _electionCandidateParticipationRepository = electionCandidateParticipationRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<IReadOnlyList<ElectionDto>> GetAllElectionsAsync()
    {
        var elections = await _electionRepository.GetAllAsync();
        return elections.Select(e => new ElectionDto
        {
            Id = e.Id,
            Name = e.Name,
            ElectionDate = e.ElectionDate,
            Status = e.Status,
            Description = e.Description,
            CreatedAt = e.CreatedAt,
            ActivatedAt = e.ActivatedAt,
            FinalizedAt = e.FinalizedAt
        }).OrderByDescending(e => e.CreatedAt).ToList();
    }

    public async Task<Result<ElectionDto>> CreateElectionAsync(CreateElectionDto dto)
    {
        var activeElection = await _electionRepository.GetActiveElectionAsync();
        if (activeElection != null)
        {
            return Result<ElectionDto>.Failure("No se puede crear una nueva elección porque ya existe una elección activa en el sistema.");
        }

        var configurationResult = await ValidateConfigurationAsync();
        if (configurationResult.IsFailure)
        {
            return Result<ElectionDto>.Failure(configurationResult.Error);
        }

        var election = new Election
        {
            Name = dto.Name.Trim(),
            ElectionDate = dto.ElectionDate,
            Status = ElectionStatus.Pending,
            Description = dto.Description?.Trim(),
            CreatedAt = DateTime.UtcNow
        };

        await _electionRepository.AddAsync(election);
        await _unitOfWork.SaveChangesAsync();

        var resultDto = new ElectionDto
        {
            Id = election.Id,
            Name = election.Name,
            ElectionDate = election.ElectionDate,
            Status = election.Status,
            Description = election.Description,
            CreatedAt = election.CreatedAt
        };

        return Result<ElectionDto>.Success(resultDto);
    }

    public async Task<Result> ActivateElectionAsync(int id)
    {
        var election = await _electionRepository.GetByIdAsync(id);
        if (election == null)
        {
            return Result.Failure("El proceso electoral no existe.");
        }

        if (election.Status != ElectionStatus.Pending)
        {
            return Result.Failure("Solo se pueden activar elecciones que se encuentren en estado Pendiente.");
        }

        var activeElection = await _electionRepository.GetActiveElectionAsync();
        if (activeElection != null)
        {
            return Result.Failure("No se puede activar la elección porque ya existe otra elección activa en el sistema.");
        }

        var configurationResult = await ValidateConfigurationAsync();
        if (configurationResult.IsFailure)
        {
            return Result.Failure(configurationResult.Error);
        }

        var configuration = configurationResult.Value;
        foreach (var office in configuration.Offices)
        {
            await _electionOfficeParticipationRepository.AddAsync(new ElectionOfficeParticipation
            {
                ElectionId = election.Id,
                ElectiveOfficeId = office.Id
            });
        }

        foreach (var party in configuration.Parties)
        {
            await _electionPartyParticipationRepository.AddAsync(new ElectionPartyParticipation
            {
                ElectionId = election.Id,
                PoliticalPartyId = party.Id
            });
        }

        foreach (var candidateId in configuration.Assignments.Select(a => a.CandidateId).Distinct())
        {
            await _electionCandidateParticipationRepository.AddAsync(new ElectionCandidateParticipation
            {
                ElectionId = election.Id,
                CandidateId = candidateId
            });
        }

        election.Status = ElectionStatus.Active;
        election.ActivatedAt = DateTime.UtcNow;

        await _electionRepository.UpdateAsync(id, election);
        await _unitOfWork.SaveChangesAsync();

        return Result.Success();
    }

    private async Task<Result<ElectionConfiguration>> ValidateConfigurationAsync()
    {
        var offices = await _electiveOfficeRepository.GetAllAsync();
        var activeOffices = offices.Where(o => o.IsActive).ToList();
        if (activeOffices.Count == 0)
        {
            return Result<ElectionConfiguration>.Failure("No hay puestos electivos activos para realizar una elección.");
        }

        var parties = await _politicalPartyRepository.GetAllAsync();
        var activeParties = parties.Where(p => p.IsActive).ToList();
        if (activeParties.Count < 2)
        {
            return Result<ElectionConfiguration>.Failure("No hay suficientes partidos políticos activos para realizar una elección.");
        }

        var candidates = await _candidateRepository.GetAllAsync();
        var activeCandidateIds = candidates.Where(c => c.IsActive).Select(c => c.Id).ToHashSet();
        var assignments = await _candidateOfficeAssignmentRepository.GetAllAsync();
        var alliances = await _politicalAllianceRepository.GetAllAsync();
        var activeAllianceIds = alliances
            .Where(a => a.IsActive && a.Status == AllianceStatus.Accepted)
            .Select(a => a.Id)
            .ToHashSet();
        var activePartyIds = activeParties.Select(p => p.Id).ToHashSet();
        var activeOfficeIds = activeOffices.Select(o => o.Id).ToHashSet();
        var validAssignments = assignments
            .Where(a => a.IsActive &&
                activeCandidateIds.Contains(a.CandidateId) &&
                activePartyIds.Contains(a.NominatingPartyId) &&
                activeOfficeIds.Contains(a.ElectiveOfficeId) &&
                (a.CandidacyType == CandidacyType.Own ||
                    (a.PoliticalAllianceId.HasValue && activeAllianceIds.Contains(a.PoliticalAllianceId.Value))))
            .ToList();

        foreach (var party in activeParties)
        {
            var missingOffices = activeOffices
                .Where(office => !validAssignments.Any(a =>
                    a.NominatingPartyId == party.Id && a.ElectiveOfficeId == office.Id))
                .Select(office => office.Name)
                .ToList();

            if (missingOffices.Count > 0)
            {
                return Result<ElectionConfiguration>.Failure(
                    $"El partido político {party.Name} ({party.Acronym}) no tiene candidatos activos para: {string.Join(", ", missingOffices)}.");
            }
        }

        return Result<ElectionConfiguration>.Success(new ElectionConfiguration(
            activeOffices,
            activeParties,
            validAssignments.Where(a => activeParties.Any(p => p.Id == a.NominatingPartyId)).ToList()));
    }

    private sealed record ElectionConfiguration(
        List<ElectiveOffice> Offices,
        List<PoliticalParty> Parties,
        List<CandidateOfficeAssignment> Assignments);

    public async Task<Result> FinalizeElectionAsync(int id)
    {
        var election = await _electionRepository.GetByIdAsync(id);
        if (election == null)
        {
            return Result.Failure("El proceso electoral no existe.");
        }

        if (election.Status != ElectionStatus.Active)
        {
            return Result.Failure("Solo se pueden finalizar elecciones que se encuentren en estado Activa.");
        }

        election.Status = ElectionStatus.Finished;
        election.FinalizedAt = DateTime.UtcNow;

        await _electionRepository.UpdateAsync(id, election);
        await _unitOfWork.SaveChangesAsync();

        return Result.Success();
    }

    public async Task<Result<ElectionResultViewModel>> GetElectionResultsAsync(int id)
    {
        var election = await _electionRepository.GetByIdAsync(id);
        if (election == null)
        {
            return Result<ElectionResultViewModel>.Failure("El proceso electoral no existe.");
        }

        if (election.Status != ElectionStatus.Finished)
        {
            return Result<ElectionResultViewModel>.Failure("Los resultados solo están disponibles para elecciones finalizadas.");
        }

        var votes = await _voteRepository.GetAllAsync();
        var electionVotes = votes.Where(v => v.ElectionId == id).ToList();

        var offices = await _electiveOfficeRepository.GetAllAsync();
        var participatedOfficeIds = electionVotes.Select(v => v.ElectiveOfficeId).ToHashSet();
        var participatedOffices = offices.Where(o => participatedOfficeIds.Contains(o.Id)).ToList();

        var parties = await _politicalPartyRepository.GetAllAsync();
        var candidates = await _candidateRepository.GetAllAsync();
        var assignments = await _candidateOfficeAssignmentRepository.GetAllAsync();
        var activeAssignments = assignments.Where(a => a.IsActive).ToList();

        var officeResults = new List<OfficeResultViewModel>();

        foreach (var office in participatedOffices)
        {
            var officeVotes = electionVotes.Where(v => v.ElectiveOfficeId == office.Id).ToList();
            int totalVotes = officeVotes.Count;

            var options = new List<OptionResultViewModel>();

            var candidateIds = activeAssignments.Where(a => a.ElectiveOfficeId == office.Id).Select(a => a.CandidateId)
                .Union(officeVotes.Where(v => !v.IsNoneOption && v.CandidateId != null).Select(v => v.CandidateId!.Value))
                .Distinct()
                .ToList();

            foreach (var candidateId in candidateIds)
            {
                var candidate = candidates.FirstOrDefault(c => c.Id == candidateId);
                if (candidate == null) continue;

                var assignment = activeAssignments.FirstOrDefault(a => a.ElectiveOfficeId == office.Id && a.CandidateId == candidateId);
                var partyId = assignment?.NominatingPartyId ?? candidate.PoliticalPartyId;
                var party = parties.FirstOrDefault(p => p.Id == partyId);

                int votesCount = officeVotes.Count(v => !v.IsNoneOption && v.CandidateId == candidateId);
                double percentage = totalVotes > 0 ? (double)votesCount / totalVotes * 100.0 : 0.0;

                options.Add(new OptionResultViewModel
                {
                    CandidateId = candidate.Id,
                    CandidateName = $"{candidate.FirstName} {candidate.LastName}",
                    PoliticalPartyName = party?.Name,
                    PoliticalPartyAcronym = party?.Acronym,
                    PoliticalPartyLogoUrl = party?.LogoUrl,
                    CandidatePhotoUrl = candidate.PhotoUrl,
                    IsNoneOption = false,
                    VotesCount = votesCount,
                    Percentage = Math.Round(percentage, 2)
                });
            }

            int noneVotesCount = officeVotes.Count(v => v.IsNoneOption);
            double nonePercentage = totalVotes > 0 ? (double)noneVotesCount / totalVotes * 100.0 : 0.0;

            options.Add(new OptionResultViewModel
            {
                CandidateId = null,
                CandidateName = "Ninguno",
                PoliticalPartyName = null,
                PoliticalPartyAcronym = null,
                PoliticalPartyLogoUrl = null,
                CandidatePhotoUrl = null,
                IsNoneOption = true,
                VotesCount = noneVotesCount,
                Percentage = Math.Round(nonePercentage, 2)
            });

            options = options.OrderByDescending(o => o.VotesCount).ToList();

            string winnerName = "Sin votos";
            string? winnerParty = null;
            string? winnerPhotoUrl = null;
            bool isTie = false;

            if (totalVotes > 0)
            {
                int maxVotes = options.Max(o => o.VotesCount);
                var topOptions = options.Where(o => o.VotesCount == maxVotes).ToList();

                if (topOptions.Count > 1)
                {
                    isTie = true;
                    winnerName = "Existe un empate en el primer lugar para este puesto electivo.";
                    winnerParty = null;
                    winnerPhotoUrl = null;
                }
                else
                {
                    var winner = topOptions.First();
                    winnerName = winner.CandidateName;
                    winnerParty = winner.PoliticalPartyAcronym;
                    winnerPhotoUrl = winner.CandidatePhotoUrl;
                }
            }

            officeResults.Add(new OfficeResultViewModel
            {
                ElectiveOfficeId = office.Id,
                ElectiveOfficeName = office.Name,
                TotalVotes = totalVotes,
                WinnerName = winnerName,
                WinnerParty = winnerParty,
                WinnerPhotoUrl = winnerPhotoUrl,
                IsTie = isTie,
                Options = options
            });
        }

        var resultViewModel = new ElectionResultViewModel
        {
            ElectionId = election.Id,
            ElectionName = election.Name,
            ElectionDescription = election.Description,
            CreatedAt = election.CreatedAt,
            ActivatedAt = election.ActivatedAt,
            FinalizedAt = election.FinalizedAt,
            OfficeResults = officeResults
        };

        return Result<ElectionResultViewModel>.Success(resultViewModel);
    }
}
