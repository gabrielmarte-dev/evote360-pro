using Application.Interfaces.Administration;
using Application.Interfaces.CitizenRegistry;
using Application.Interfaces.PoliticalOrganizations;
using Application.ViewModels.Elecciones;
using Domain.Enums;
using Domain.Interfaces;
using Domain.Interfaces.Generic;
using Domain.Entities;

namespace Application.Services.Administration;

public class AdminService : IAdminService
{
    private readonly ICitizenService _citizenService;
    private readonly IPoliticalPartyService _politicalPartyService;
    private readonly IElectionRepository _electionRepository;
    private readonly IVoteRepository _voteRepository;
    private readonly IElectionParticipationRepository _electionParticipationRepository;
    private readonly IGenericRepository<ElectionPartyParticipation> _electionPartyParticipationRepository;
    private readonly IGenericRepository<ElectionCandidateParticipation> _electionCandidateParticipationRepository;

    public AdminService(
        ICitizenService citizenService,
        IPoliticalPartyService politicalPartyService,
        IElectionRepository electionRepository,
        IVoteRepository voteRepository,
        IElectionParticipationRepository electionParticipationRepository,
        IGenericRepository<ElectionPartyParticipation> electionPartyParticipationRepository,
        IGenericRepository<ElectionCandidateParticipation> electionCandidateParticipationRepository)
    {
        _citizenService = citizenService;
        _politicalPartyService = politicalPartyService;
        _electionRepository = electionRepository;
        _voteRepository = voteRepository;
        _electionParticipationRepository = electionParticipationRepository;
        _electionPartyParticipationRepository = electionPartyParticipationRepository;
        _electionCandidateParticipationRepository = electionCandidateParticipationRepository;
    }

    public async Task<ElectionViewModel?> GetActiveElectionAsync()
    {
        var elections = await _electionRepository.GetAllAsync();
        var activeElectionDto = elections.FirstOrDefault(e => e.Status == ElectionStatus.Active);
        if (activeElectionDto == null)
        {
            return null;
        }
        return new ElectionViewModel
        {
            Id = activeElectionDto.Id,
            Name = activeElectionDto.Name,
            ElectionDate = activeElectionDto.ElectionDate,
            Status = activeElectionDto.Status,
            Description = activeElectionDto.Description,
            CreatedAt = activeElectionDto.CreatedAt,
            ActivatedAt = activeElectionDto.ActivatedAt,
            FinalizedAt = activeElectionDto.FinalizedAt
        };
    }

    public async Task<List<ElectionViewModel>> GetHistoricalElectionsByYearAsync(int year)
    {
        var elections = await _electionRepository.GetAllAsync();
        var finishedElections = elections.Where(e => e.Status == ElectionStatus.Finished && e.ElectionDate.Year == year).ToList();

        var votes = await _voteRepository.GetAllAsync();
        var participations = await _electionParticipationRepository.GetAllAsync();
        var partyParticipations = await _electionPartyParticipationRepository.GetAllAsync();
        var candidateParticipations = await _electionCandidateParticipationRepository.GetAllAsync();

        var result = new List<ElectionViewModel>();

        foreach (var e in finishedElections)
        {
            int partiesCount = partyParticipations.Count(p => p.ElectionId == e.Id);
            int candidatesCount = candidateParticipations.Count(p => p.ElectionId == e.Id);

            // Compatibility for elections completed before participation tracking existed.
            if (partiesCount == 0)
            {
                partiesCount = votes
                    .Where(v => v.ElectionId == e.Id && v.PoliticalPartyId != null && !v.IsNoneOption)
                    .Select(v => v.PoliticalPartyId)
                    .Distinct()
                    .Count();
            }

            if (candidatesCount == 0)
            {
                candidatesCount = votes
                    .Where(v => v.ElectionId == e.Id && v.CandidateId != null && !v.IsNoneOption)
                    .Select(v => v.CandidateId)
                    .Distinct()
                    .Count();
            }

            int citizensVotedCount = participations
                .Count(p => p.ElectionId == e.Id && p.VotingCompleted);

            result.Add(new ElectionViewModel
            {
                Id = e.Id,
                Name = e.Name,
                ElectionDate = e.ElectionDate,
                Status = e.Status,
                Description = e.Description,
                CreatedAt = e.CreatedAt,
                ActivatedAt = e.ActivatedAt,
                FinalizedAt = e.FinalizedAt,
                PartiesCount = partiesCount,
                CandidatesCount = candidatesCount,
                CitizensVotedCount = citizensVotedCount
            });
        }

        return result;
    }

    public async Task<List<int>> GetHistoricalElectionYearsAsync()
    {
        var elections = await _electionRepository.GetAllAsync();
        return elections
            .Where(e => e.Status == ElectionStatus.Finished)
            .Select(e => e.ElectionDate.Year)
            .Distinct()
            .ToList();
    }

    public async Task<int> GetTotalActivePartiesAsync()
    {
        var parties = await _politicalPartyService.GetAllPartiesAsync();
        return parties.Count(p => p.IsActive);
    }

    public async Task<int> GetTotalCitizensAsync()
    {
        var citizens = await _citizenService.GetAllCitizensAsync();
        return citizens.Count();
    }
}
