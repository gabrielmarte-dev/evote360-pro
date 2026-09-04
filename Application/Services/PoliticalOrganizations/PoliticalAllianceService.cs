using Application.Dtos.PoliticalAlliance;
using Application.Dtos.PoliticalParty;
using Application.Interfaces.PoliticalOrganizations;
using Domain.Entities;
using Domain.Enums;
using Domain.Interfaces;

namespace Application.Services.PoliticalOrganizations;

public class PoliticalAllianceService : IPoliticalAllianceService
{
    private readonly IPoliticalAllianceRepository _politicalAllianceRepository;
    private readonly IPoliticalPartyRepository _politicalPartyRepository;
    private readonly IElectionRepository _electionRepository;
    private readonly ICandidateOfficeAssignmentRepository _candidateOfficeAssignmentRepository;
    private readonly ICandidateRepository _candidateRepository;
    private readonly IUnitOfWork _unitOfWork;

    public PoliticalAllianceService(
        IPoliticalAllianceRepository politicalAllianceRepository,
        IPoliticalPartyRepository politicalPartyRepository,
        IElectionRepository electionRepository,
        ICandidateOfficeAssignmentRepository candidateOfficeAssignmentRepository,
        ICandidateRepository candidateRepository,
        IUnitOfWork unitOfWork)
    {
        _politicalAllianceRepository = politicalAllianceRepository;
        _politicalPartyRepository = politicalPartyRepository;
        _electionRepository = electionRepository;
        _candidateOfficeAssignmentRepository = candidateOfficeAssignmentRepository;
        _candidateRepository = candidateRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<IReadOnlyList<PoliticalAllianceDto>> GetListAlliancesForPartyAsync(int partyId)
    {
        var alliances = await _politicalAllianceRepository.GetAllAsync();
        var parties = await _politicalPartyRepository.GetAllAsync();
        var partyMap = parties.ToDictionary(p => p.Id);

        var dtoList = new List<PoliticalAllianceDto>();
        var activePartyAlliances = alliances.Where(x => x.IsActive && (x.RequestingPartyId == partyId || x.ReceivingPartyId == partyId));

        foreach (var a in activePartyAlliances)
        {
            partyMap.TryGetValue(a.RequestingPartyId, out var reqParty);
            partyMap.TryGetValue(a.ReceivingPartyId, out var recParty);

            dtoList.Add(new PoliticalAllianceDto
            {
                Id = a.Id,
                RequestingPartyId = a.RequestingPartyId,
                RequestingPartyName = reqParty?.Name ?? "Desconocido",
                RequestingPartyAcronym = reqParty?.Acronym ?? "DESC",
                RequestingPartyLogoUrl = reqParty?.LogoUrl,
                ReceivingPartyId = a.ReceivingPartyId,
                ReceivingPartyName = recParty?.Name ?? "Desconocido",
                ReceivingPartyAcronym = recParty?.Acronym ?? "DESC",
                ReceivingPartyLogoUrl = recParty?.LogoUrl,
                Status = a.Status,
                StatusDescription = GetStatusDescription(a.Status),
                RequestedAt = a.RequestedAt,
                RespondedAt = a.RespondedAt,
                IsActive = a.IsActive
            });
        }

        return dtoList;
    }

    public async Task<IReadOnlyList<PoliticalPartyDto>> GetAvailablePartiesForRequestAsync(int partyId)
    {
        var parties = await _politicalPartyRepository.GetAllAsync();
        var alliances = await _politicalAllianceRepository.GetAllAsync();

        var partiesWithActiveAlliance = alliances
            .Where(a => a.IsActive && a.Status == AllianceStatus.Accepted)
            .SelectMany(a => new[] { a.RequestingPartyId, a.ReceivingPartyId })
            .ToHashSet();

        var pendingAllianceParties = alliances
            .Where(a => a.IsActive && a.Status == AllianceStatus.Pending && 
                       (a.RequestingPartyId == partyId || a.ReceivingPartyId == partyId))
            .Select(a => a.RequestingPartyId == partyId ? a.ReceivingPartyId : a.RequestingPartyId)
            .ToHashSet();

        var availableParties = parties
            .Where(p => p.Id != partyId && 
                        p.IsActive && 
                        !partiesWithActiveAlliance.Contains(p.Id) && 
                        !pendingAllianceParties.Contains(p.Id))
            .Select(p => new PoliticalPartyDto
            {
                Id = p.Id,
                Name = p.Name,
                Acronym = p.Acronym,
                Description = p.Description,
                LogoUrl = p.LogoUrl,
                IsActive = p.IsActive,
                CreatedAt = p.CreatedAt,
                UpdatedAt = p.UpdatedAt
            })
            .ToList();

        return availableParties;
    }

    public async Task<Result<PoliticalAllianceDto>> SendAllianceRequestAsync(int requestingPartyId, int receivingPartyId)
    {
        var activeElection = await _electionRepository.GetActiveElectionAsync();
        if (activeElection != null)
        {
            return Result<PoliticalAllianceDto>.Failure("No se pueden modificar alianzas políticas mientras exista una elección activa.");
        }

        if (requestingPartyId == receivingPartyId)
        {
            return Result<PoliticalAllianceDto>.Failure("Un partido político no puede enviarse una solicitud de alianza a sí mismo.");
        }

        var requestingParty = await _politicalPartyRepository.GetByIdAsync(requestingPartyId);
        var receivingParty = await _politicalPartyRepository.GetByIdAsync(receivingPartyId);

        if (requestingParty == null || !requestingParty.IsActive)
        {
            return Result<PoliticalAllianceDto>.Failure("Su partido político no está activo o no existe.");
        }

        if (receivingParty == null || !receivingParty.IsActive)
        {
            return Result<PoliticalAllianceDto>.Failure("El partido político destinatario no está activo o no existe.");
        }

        if (await HasActiveAllianceAsync(requestingPartyId))
        {
            return Result<PoliticalAllianceDto>.Failure("Su partido político ya cuenta con una alianza activa vigente.");
        }

        if (await HasActiveAllianceAsync(receivingPartyId))
        {
            return Result<PoliticalAllianceDto>.Failure("El partido político destinatario ya cuenta con una alianza activa vigente.");
        }

        var alliances = await _politicalAllianceRepository.GetAllAsync();
        var hasPending = alliances.Any(a => a.IsActive && a.Status == AllianceStatus.Pending &&
            ((a.RequestingPartyId == requestingPartyId && a.ReceivingPartyId == receivingPartyId) ||
             (a.RequestingPartyId == receivingPartyId && a.ReceivingPartyId == requestingPartyId)));

        if (hasPending)
        {
            return Result<PoliticalAllianceDto>.Failure("Ya existe una solicitud de alianza pendiente entre estos partidos.");
        }

        var alliance = new PoliticalAlliance
        {
            RequestingPartyId = requestingPartyId,
            ReceivingPartyId = receivingPartyId,
            Status = AllianceStatus.Pending,
            RequestedAt = DateTime.UtcNow,
            IsActive = true
        };

        await _politicalAllianceRepository.AddAsync(alliance);
        await _unitOfWork.SaveChangesAsync();

        var resultDto = new PoliticalAllianceDto
        {
            Id = alliance.Id,
            RequestingPartyId = alliance.RequestingPartyId,
            RequestingPartyName = requestingParty.Name,
            RequestingPartyAcronym = requestingParty.Acronym,
            RequestingPartyLogoUrl = requestingParty.LogoUrl,
            ReceivingPartyId = alliance.ReceivingPartyId,
            ReceivingPartyName = receivingParty.Name,
            ReceivingPartyAcronym = receivingParty.Acronym,
            ReceivingPartyLogoUrl = receivingParty.LogoUrl,
            Status = alliance.Status,
            StatusDescription = GetStatusDescription(alliance.Status),
            RequestedAt = alliance.RequestedAt,
            IsActive = alliance.IsActive
        };

        return Result<PoliticalAllianceDto>.Success(resultDto);
    }

    public async Task<Result> AcceptAllianceRequestAsync(int allianceId, int receivingPartyId)
    {
        var activeElection = await _electionRepository.GetActiveElectionAsync();
        if (activeElection != null)
        {
            return Result.Failure("No se pueden modificar alianzas políticas mientras exista una elección activa.");
        }

        var alliance = await _politicalAllianceRepository.GetByIdAsync(allianceId);
        if (alliance == null || !alliance.IsActive || alliance.Status != AllianceStatus.Pending)
        {
            return Result.Failure("La solicitud de alianza no existe o ya no está pendiente.");
        }

        if (alliance.ReceivingPartyId != receivingPartyId)
        {
            return Result.Failure("Su partido político no es el destinatario de esta solicitud.");
        }

        if (await HasActiveAllianceAsync(alliance.RequestingPartyId))
        {
            return Result.Failure("El partido que envió la solicitud ya cuenta con una alianza activa vigente.");
        }

        if (await HasActiveAllianceAsync(alliance.ReceivingPartyId))
        {
            return Result.Failure("Su partido político ya cuenta con una alianza activa vigente.");
        }

        alliance.Status = AllianceStatus.Accepted;
        alliance.RespondedAt = DateTime.UtcNow;

        await _politicalAllianceRepository.UpdateAsync(allianceId, alliance);
        await _unitOfWork.SaveChangesAsync();

        return Result.Success();
    }

    public async Task<Result> RejectAllianceRequestAsync(int allianceId, int receivingPartyId)
    {
        var activeElection = await _electionRepository.GetActiveElectionAsync();
        if (activeElection != null)
        {
            return Result.Failure("No se pueden modificar alianzas políticas mientras exista una elección activa.");
        }

        var alliance = await _politicalAllianceRepository.GetByIdAsync(allianceId);
        if (alliance == null || !alliance.IsActive || alliance.Status != AllianceStatus.Pending)
        {
            return Result.Failure("La solicitud de alianza no existe o ya no está pendiente.");
        }

        if (alliance.ReceivingPartyId != receivingPartyId)
        {
            return Result.Failure("Su partido político no es el destinatario de esta solicitud.");
        }

        alliance.Status = AllianceStatus.Rejected;
        alliance.RespondedAt = DateTime.UtcNow;

        await _politicalAllianceRepository.UpdateAsync(allianceId, alliance);
        await _unitOfWork.SaveChangesAsync();

        return Result.Success();
    }

    public async Task<Result> CancelAllianceRequestAsync(int allianceId, int requestingPartyId)
    {
        var activeElection = await _electionRepository.GetActiveElectionAsync();
        if (activeElection != null)
        {
            return Result.Failure("No se pueden modificar alianzas políticas mientras exista una elección activa.");
        }

        var alliance = await _politicalAllianceRepository.GetByIdAsync(allianceId);
        if (alliance == null || !alliance.IsActive)
        {
            return Result.Failure("La solicitud de alianza no existe o ya no está activa.");
        }

        if (alliance.RequestingPartyId != requestingPartyId)
        {
            return Result.Failure("Su partido político no es el emisor de esta solicitud.");
        }

        if (alliance.Status == AllianceStatus.Accepted)
        {
            return Result.Failure("No se puede eliminar una solicitud aceptada porque ya generó una alianza vigente. Para terminarla debe eliminar la alianza desde el listado de alianzas vigentes.");
        }

        if (alliance.Status != AllianceStatus.Pending)
        {
            return Result.Failure("No se puede cancelar una solicitud que ya fue respondida.");
        }


        alliance.IsActive = false;

        await _politicalAllianceRepository.UpdateAsync(allianceId, alliance);
        await _unitOfWork.SaveChangesAsync();

        return Result.Success();
    }

    private async Task<bool> HasActiveAllianceAsync(int partyId)
    {
        var alliances = await _politicalAllianceRepository.GetAllAsync();
        return alliances.Any(a => a.IsActive && a.Status == AllianceStatus.Accepted && (a.RequestingPartyId == partyId || a.ReceivingPartyId == partyId));
    }

    private static string GetStatusDescription(AllianceStatus status) => status switch
    {
        AllianceStatus.Pending => "Pendiente",
        AllianceStatus.Accepted => "Aceptada",
        AllianceStatus.Rejected => "Rechazada",
        _ => status.ToString()
    };

    public async Task<Result> CanRequestAllianceAsync(int partyId)
    {
        if (await HasActiveAllianceAsync(partyId))
        {
            return Result.Failure("Su partido político ya cuenta con una alianza activa vigente.");
        }
        return Result.Success();
    }

    public async Task<Result> TerminateAllianceAsync(int allianceId, int partyId)
    {
        var activeElection = await _electionRepository.GetActiveElectionAsync();
        if (activeElection != null)
        {
            return Result.Failure("No se pueden modificar alianzas políticas mientras exista una elección activa.");
        }

        var alliance = await _politicalAllianceRepository.GetByIdAsync(allianceId);
        if (alliance == null || !alliance.IsActive || alliance.Status != AllianceStatus.Accepted)
        {
            return Result.Failure("La alianza no existe o no está vigente.");
        }

        if (alliance.RequestingPartyId != partyId && alliance.ReceivingPartyId != partyId)
        {
            return Result.Failure("Su partido político no forma parte de esta alianza.");
        }

        var candidates = await _candidateRepository.GetAllAsync();
        var assignments = await _candidateOfficeAssignmentRepository.GetAllAsync();

        bool hasAlliedAssignments = assignments.Any(a => a.IsActive && 
            ((candidates.Any(c => c.Id == a.CandidateId && c.PoliticalPartyId == alliance.RequestingPartyId) && a.NominatingPartyId == alliance.ReceivingPartyId) ||
             (candidates.Any(c => c.Id == a.CandidateId && c.PoliticalPartyId == alliance.ReceivingPartyId) && a.NominatingPartyId == alliance.RequestingPartyId)));

        if (hasAlliedAssignments)
        {
            return Result.Failure("No se puede eliminar esta alianza porque existen candidatos aliados asignados entre estos partidos. Primero deben eliminarse las asignaciones correspondientes desde el módulo Asignar candidato a puesto.");
        }

        alliance.IsActive = false;
        await _politicalAllianceRepository.UpdateAsync(allianceId, alliance);
        await _unitOfWork.SaveChangesAsync();

        return Result.Success();
    }
}
