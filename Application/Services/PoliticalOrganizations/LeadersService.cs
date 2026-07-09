using Application.ViewModels.Leader;
using Application.ViewModels.ElectiveOffice;
using Domain.Enums;
using Domain.Interfaces;
using Application.Interfaces.PoliticalOrganizations;

namespace Application.Services.PoliticalOrganizations;

public class LeadersService : ILeadersService
{
    private readonly IUserRepository _userRepository;
    private readonly IPoliticalPartyRepository _politicalPartyRepository;
    private readonly ICandidateRepository _candidateRepository;
    private readonly IPoliticalAllianceRepository _politicalAllianceRepository;
    private readonly ICandidateOfficeAssignmentRepository _candidateOfficeAssignmentRepository;
    private readonly IElectiveOfficeRepository _electiveOfficeRepository;

    public LeadersService(
        IUserRepository userRepository,
        IPoliticalPartyRepository politicalPartyRepository,
        ICandidateRepository candidateRepository,
        IPoliticalAllianceRepository politicalAllianceRepository,
        ICandidateOfficeAssignmentRepository candidateOfficeAssignmentRepository,
        IElectiveOfficeRepository electiveOfficeRepository)
    {
        _userRepository = userRepository;
        _politicalPartyRepository = politicalPartyRepository;
        _candidateRepository = candidateRepository;
        _politicalAllianceRepository = politicalAllianceRepository;
        _candidateOfficeAssignmentRepository = candidateOfficeAssignmentRepository;
        _electiveOfficeRepository = electiveOfficeRepository;
    }

    public async Task<LeaderDashboardViewModel?> GetDashboardAsync(int userId)
    {
        var user = await _userRepository.GetByIdAsync(userId);
        if (user == null || user.PoliticalPartyId == null)
        {
            return null;
        }

        int partyId = user.PoliticalPartyId.Value;

        var party = await _politicalPartyRepository.GetByIdAsync(partyId);
        if (party == null)
        {
            return null;
        }

        var candidates = await _candidateRepository.GetAllAsync();
        var ownCandidates = candidates.Where(c => c.PoliticalPartyId == partyId).ToList();
        
        int activeCandidatesCount = ownCandidates.Count(c => c.IsActive);
        int inactiveCandidatesCount = ownCandidates.Count(c => !c.IsActive);

        var assignments = await _candidateOfficeAssignmentRepository.GetAllAsync();
        var activeAssignments = assignments.Where(a => a.IsActive).ToList();
        var assignedCandidateIds = activeAssignments.Select(a => a.CandidateId).ToHashSet();
        int assignedCandidatesCount = ownCandidates.Count(c => assignedCandidateIds.Contains(c.Id));

        var alliances = await _politicalAllianceRepository.GetAllAsync();
        int activeAlliancesCount = alliances.Count(a => a.IsActive && a.Status == AllianceStatus.Accepted && 
                                                         (a.RequestingPartyId == partyId || a.ReceivingPartyId == partyId));
        int pendingReceivedAlliancesCount = alliances.Count(a => a.IsActive && a.Status == AllianceStatus.Pending && 
                                                             a.ReceivingPartyId == partyId);

        var unassignedOffices = await GetUnassignedOfficesAsync(partyId);

        return new LeaderDashboardViewModel
        {
            PartyName = party.Name,
            PartyAcronym = party.Acronym,
            PartyLogoUrl = party.LogoUrl,
            TotalCandidates = activeCandidatesCount,
            ActiveAlliances = activeAlliancesCount,
            PendingAlliances = pendingReceivedAlliancesCount,
            UnassignedOffices = unassignedOffices,
            
            ActiveCandidatesCount = activeCandidatesCount,
            InactiveCandidatesCount = inactiveCandidatesCount,
            AssignedCandidatesCount = assignedCandidatesCount,
            ActiveAlliancesCount = activeAlliancesCount,
            PendingReceivedAlliancesCount = pendingReceivedAlliancesCount
        };
    }

    // private async Task<int> GetTotalActiveCandidatesAsync(int partyId)
    // {
    //     var candidates = await _candidateRepository.GetAllAsync();
    //     return candidates.Count(c => c.PoliticalPartyId == partyId && c.IsActive);
    // }

    // private async Task<AllianceCountsDto> GetAlliancesCountAsync(int partyId)
    // {
    //     var alliances = await _politicalAllianceRepository.GetAllAsync();

    //     int active = alliances.Count(a => a.IsActive &&
    //                                        a.Status == AllianceStatus.Accepted &&
    //                                        (a.RequestingPartyId == partyId || a.ReceivingPartyId == partyId));

    //     int pending = alliances.Count(a => a.IsActive &&
    //                                         a.Status == AllianceStatus.Pending &&
    //                                         (a.RequestingPartyId == partyId || a.ReceivingPartyId == partyId));

    //     return new AllianceCountsDto
    //     {
    //         Active = active,
    //         Pending = pending
    //     };
    // }

    private async Task<List<ElectiveOfficeViewModel>> GetUnassignedOfficesAsync(int partyId)
    {
        var offices = await _electiveOfficeRepository.GetAllAsync();
        var activeOffices = offices.Where(o => o.IsActive).ToList();

        var assignments = await _candidateOfficeAssignmentRepository.GetAllAsync();
        var partyActiveAssignments = assignments
            .Where(a => a.IsActive && a.NominatingPartyId == partyId)
            .Select(a => a.ElectiveOfficeId)
            .ToHashSet();

        return activeOffices
            .Where(o => !partyActiveAssignments.Contains(o.Id))
            .Select(o => new ElectiveOfficeViewModel
            {
                Id = o.Id,
                Name = o.Name,
                Description = o.Description,
                IsActive = o.IsActive,
                CreatedAt = o.CreatedAt,
                UpdatedAt = o.UpdatedAt
            })
            .ToList();
    }
}