using Application.Dtos.PoliticalParty;
using Application.Interfaces.PoliticalOrganizations;
using Domain.Enums;
using Domain.Interfaces;

namespace Application.Services.PoliticalOrganizations;

public class LeaderAssignmentService : ILeaderAssignmentService
{
    private readonly IUserRepository _userRepository;
    private readonly IPoliticalPartyRepository _politicalPartyRepository;
    private readonly IElectionRepository _electionRepository;
    private readonly IUnitOfWork _unitOfWork;

    public LeaderAssignmentService(
        IUserRepository userRepository,
        IPoliticalPartyRepository politicalPartyRepository,
        IElectionRepository electionRepository,
        IUnitOfWork unitOfWork)
    {
        _userRepository = userRepository;
        _politicalPartyRepository = politicalPartyRepository;
        _electionRepository = electionRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<int?> GetPoliticalPartyIdByUserIdAsync(int userId)
    {
        var user = await _userRepository.GetByIdAsync(userId);
        return user?.PoliticalPartyId;
    }

    public async Task<IReadOnlyList<PoliticalPartyDto>> GetAvailablePartiesForLeadersAsync(int? editingUserId = null)
    {
        var users = await _userRepository.GetAllAsync();
        var parties = await _politicalPartyRepository.GetAllAsync();

        var assignedPartyIds = users
            .Where(u => u.Role == UserRole.Leader && u.PoliticalPartyId.HasValue && u.Id != editingUserId)
            .Select(u => u.PoliticalPartyId!.Value)
            .ToHashSet();

        var availableParties = parties
            .Where(p => p.IsActive && !assignedPartyIds.Contains(p.Id))
            .Select(p => new PoliticalPartyDto
            {
                Id = p.Id,
                Name = p.Name,
                Description = p.Description,
                Acronym = p.Acronym,
                LogoUrl = p.LogoUrl,
                IsActive = p.IsActive,
                CreatedAt = p.CreatedAt,
                UpdatedAt = p.UpdatedAt
            })
            .ToList();

        return availableParties;
    }

    public async Task<IReadOnlyList<Application.Dtos.Leader.LeaderAssignmentDto>> GetLeaderAssignmentsAsync()
    {
        var users = await _userRepository.GetAllAsync();
        var parties = await _politicalPartyRepository.GetAllAsync();
        var partyMap = parties.ToDictionary(p => p.Id);

        var assignedLeaders = users
            .Where(u => u.Role == UserRole.Leader && u.PoliticalPartyId.HasValue)
            .Select(u => {
                partyMap.TryGetValue(u.PoliticalPartyId!.Value, out var party);
                return new Application.Dtos.Leader.LeaderAssignmentDto
                {
                    LeaderId = u.Id,
                    LeaderFullName = $"{u.FirstName} {u.LastName}",
                    Username = u.Username,
                    PartyId = u.PoliticalPartyId!.Value,
                    PartyName = party?.Name ?? "Desconocido",
                    PartyAcronym = party?.Acronym ?? "DESC",
                    IsLeaderActive = u.IsActive,
                    IsPartyActive = party?.IsActive ?? false
                };
            })
            .ToList();

        return assignedLeaders;
    }

    public async Task<Result> AssignLeaderAsync(int leaderId, int partyId)
    {
        var activeElection = await _electionRepository.GetActiveElectionAsync();
        if (activeElection != null)
        {
            return Result.Failure("No se pueden modificar asignaciones de dirigentes políticos mientras exista una elección activa.");
        }

        var leader = await _userRepository.GetByIdAsync(leaderId);
        if (leader == null || leader.Role != UserRole.Leader || !leader.IsActive)
        {
            return Result.Failure("El dirigente político seleccionado no es válido o está inactivo.");
        }

        var party = await _politicalPartyRepository.GetByIdAsync(partyId);
        if (party == null || !party.IsActive)
        {
            return Result.Failure("El partido político seleccionado no es válido o está inactivo.");
        }

        if (leader.PoliticalPartyId.HasValue)
        {
            return Result.Failure("Este dirigente ya está relacionado con otro partido político.");
        }

        var users = await _userRepository.GetAllAsync();
        bool partyAlreadyAssigned = users.Any(u => u.Role == UserRole.Leader && u.PoliticalPartyId == partyId);
        if (partyAlreadyAssigned)
        {
            return Result.Failure("Este partido político ya tiene un dirigente asignado.");
        }

        leader.PoliticalPartyId = partyId;
        leader.UpdatedAt = DateTime.UtcNow;

        await _userRepository.UpdateAsync(leaderId, leader);
        await _unitOfWork.SaveChangesAsync();

        return Result.Success();
    }

    public async Task<Result> RemoveAssignmentAsync(int leaderId)
    {
        var activeElection = await _electionRepository.GetActiveElectionAsync();
        if (activeElection != null)
        {
            return Result.Failure("No se pueden modificar asignaciones de dirigentes políticos mientras exista una elección activa.");
        }

        var leader = await _userRepository.GetByIdAsync(leaderId);
        if (leader == null || leader.Role != UserRole.Leader)
        {
            return Result.Failure("El dirigente político no existe.");
        }

        leader.PoliticalPartyId = null;
        leader.UpdatedAt = DateTime.UtcNow;

        await _userRepository.UpdateAsync(leaderId, leader);
        await _unitOfWork.SaveChangesAsync();

        return Result.Success();
    }
}
