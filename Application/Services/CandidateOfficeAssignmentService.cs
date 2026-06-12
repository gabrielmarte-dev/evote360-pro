using Application.Dtos.CandidateOfficeAssignment;
using Application.Interfaces;
using Application.ViewModels.CandidateOfficeAssignment;
using Domain.Entities;
using Domain.Enums;
using Domain.Interfaces;
using Microsoft.AspNetCore.Mvc.Rendering;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Application.Services;

public class CandidateOfficeAssignmentService : ICandidateOfficeAssignmentService
{
    private readonly ICandidateOfficeAssignmentRepository _candidateOfficeAssignmentRepository;
    private readonly ICandidateRepository _candidateRepository;
    private readonly IElectiveOfficeRepository _electiveOfficeRepository;
    private readonly IPoliticalAllianceRepository _politicalAllianceRepository;
    private readonly IPoliticalPartyRepository _politicalPartyRepository;
    private readonly IElectionRepository _electionRepository;
    private readonly IUnitOfWork _unitOfWork;

    public CandidateOfficeAssignmentService(
        ICandidateOfficeAssignmentRepository candidateOfficeAssignmentRepository,
        ICandidateRepository candidateRepository,
        IElectiveOfficeRepository electiveOfficeRepository,
        IPoliticalAllianceRepository politicalAllianceRepository,
        IPoliticalPartyRepository politicalPartyRepository,
        IElectionRepository electionRepository,
        IUnitOfWork unitOfWork)
    {
        _candidateOfficeAssignmentRepository = candidateOfficeAssignmentRepository;
        _candidateRepository = candidateRepository;
        _electiveOfficeRepository = electiveOfficeRepository;
        _politicalAllianceRepository = politicalAllianceRepository;
        _politicalPartyRepository = politicalPartyRepository;
        _electionRepository = electionRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<IReadOnlyList<CandidateOfficeAssignmentDto>> GetActiveAssignmentsByPartyAsync(int partyId)
    {
        var assignments = await _candidateOfficeAssignmentRepository.GetAllAsync();
        var candidates = await _candidateRepository.GetAllAsync();
        var offices = await _electiveOfficeRepository.GetAllAsync();
        var parties = await _politicalPartyRepository.GetAllAsync();

        var candidateMap = candidates.ToDictionary(c => c.Id);
        var officeMap = offices.ToDictionary(o => o.Id);
        var partyMap = parties.ToDictionary(p => p.Id);

        var activeAssignments = assignments.Where(a => a.IsActive && a.NominatingPartyId == partyId);
        var dtoList = new List<CandidateOfficeAssignmentDto>();

        foreach (var a in activeAssignments)
        {
            candidateMap.TryGetValue(a.CandidateId, out var candidate);
            officeMap.TryGetValue(a.ElectiveOfficeId, out var office);
            partyMap.TryGetValue(a.NominatingPartyId, out var party);

            dtoList.Add(new CandidateOfficeAssignmentDto
            {
                Id = a.Id,
                NominatingPartyId = a.NominatingPartyId,
                NominatingPartyName = party?.Name ?? "Desconocido",
                NominatingPartyAcronym = party?.Acronym ?? "DESC",
                CandidateId = a.CandidateId,
                CandidateFullName = candidate != null ? $"{candidate.FirstName} {candidate.LastName}" : "Desconocido",
                CandidatePhotoUrl = candidate?.PhotoUrl,
                ElectiveOfficeId = a.ElectiveOfficeId,
                ElectiveOfficeName = office?.Name ?? "Desconocido",
                CandidacyType = a.CandidacyType,
                PoliticalAllianceId = a.PoliticalAllianceId,
                OriginAssignmentId = a.OriginAssignmentId,
                IsActive = a.IsActive,
                AssignedAt = a.AssignedAt,
                RemovedAt = a.RemovedAt
            });
        }

        return dtoList;
    }

    public async Task<AssignCandidateOfficeViewModel> GetAssignFormModelAsync(int partyId)
    {
        var offices = await _electiveOfficeRepository.GetAllAsync();
        var activeOffices = offices.Where(o => o.IsActive).ToList();

        var allCandidates = await _candidateRepository.GetAllAsync();
        var ownCandidates = allCandidates.Where(c => c.PoliticalPartyId == partyId && c.IsActive).ToList();

        var alliances = await _politicalAllianceRepository.GetAllAsync();
        var activeAlliances = alliances.Where(a => a.IsActive && a.Status == AllianceStatus.Accepted && 
                                                   (a.RequestingPartyId == partyId || a.ReceivingPartyId == partyId)).ToList();

        var alliedPartyIds = activeAlliances.Select(a => a.RequestingPartyId == partyId ? a.ReceivingPartyId : a.RequestingPartyId).ToHashSet();
        var alliedCandidates = allCandidates.Where(c => c.IsActive && alliedPartyIds.Contains(c.PoliticalPartyId)).ToList();

        var assignments = await _candidateOfficeAssignmentRepository.GetAllAsync();
        var activeAssignments = assignments.Where(a => a.IsActive).ToList();

        var selectListCandidates = new List<SelectListItem>();

        // Candidatos propios no asignados
        foreach (var c in ownCandidates)
        {
            bool isAssigned = activeAssignments.Any(a => a.NominatingPartyId == partyId && a.CandidateId == c.Id);
            if (!isAssigned)
            {
                selectListCandidates.Add(new SelectListItem
                {
                    Value = c.Id.ToString(),
                    Text = $"{c.FirstName} {c.LastName} (Propio)"
                });
            }
        }

        // Candidatos aliados
        var parties = await _politicalPartyRepository.GetAllAsync();
        var partyMap = parties.ToDictionary(p => p.Id);

        foreach (var c in alliedCandidates)
        {
            // Validar que no esté asignado en el partido del dirigente
            bool isAssignedInLeaderParty = activeAssignments.Any(a => a.NominatingPartyId == partyId && a.CandidateId == c.Id);
            if (isAssignedInLeaderParty) continue;

            // Debe tener una asignación propia en su origen
            var originAssignment = activeAssignments.FirstOrDefault(a => a.NominatingPartyId == c.PoliticalPartyId && 
                                                                        a.CandidateId == c.Id && 
                                                                        a.CandidacyType == CandidacyType.Own);
            if (originAssignment != null)
            {
                partyMap.TryGetValue(c.PoliticalPartyId, out var originParty);
                selectListCandidates.Add(new SelectListItem
                {
                    Value = c.Id.ToString(),
                    Text = $"{c.FirstName} {c.LastName} (Aliado - {originParty?.Acronym ?? "DESC"})"
                });
            }
        }

        // Puestos activos sin asignar por el partido del dirigente
        var unassignedOffices = activeOffices
            .Where(o => !activeAssignments.Any(a => a.NominatingPartyId == partyId && a.ElectiveOfficeId == o.Id))
            .Select(o => new SelectListItem
            {
                Value = o.Id.ToString(),
                Text = o.Name
            })
            .ToList();

        return new AssignCandidateOfficeViewModel
        {
            AvailableCandidates = selectListCandidates,
            AvailableOffices = unassignedOffices
        };
    }

    public async Task<Result<CandidateOfficeAssignmentDto>> AssignCandidateAsync(int partyId, AssignCandidateOfficeDto dto)
    {
        // 1. Elección Activa (Congelación)
        var activeElection = await _electionRepository.GetActiveElectionAsync();
        if (activeElection != null)
        {
            return Result<CandidateOfficeAssignmentDto>.Failure("No se pueden gestionar asignaciones de candidatos mientras exista una elección activa en el sistema.");
        }

        // 2. Puesto Activo
        var office = await _electiveOfficeRepository.GetByIdAsync(dto.ElectiveOfficeId);
        if (office == null || !office.IsActive)
        {
            return Result<CandidateOfficeAssignmentDto>.Failure("El puesto electivo seleccionado no existe o está inactivo.");
        }

        // 3. Candidato Activo
        var candidate = await _candidateRepository.GetByIdAsync(dto.CandidateId);
        if (candidate == null || !candidate.IsActive)
        {
            return Result<CandidateOfficeAssignmentDto>.Failure("El candidato seleccionado no existe o está inactivo.");
        }

        var assignments = await _candidateOfficeAssignmentRepository.GetAllAsync();
        var activeAssignments = assignments.Where(a => a.IsActive).ToList();

        // 4. Un Candidato por Puesto por Partido
        var existingOfficeAssignment = activeAssignments.FirstOrDefault(a => a.NominatingPartyId == partyId && a.ElectiveOfficeId == dto.ElectiveOfficeId);
        if (existingOfficeAssignment != null)
        {
            return Result<CandidateOfficeAssignmentDto>.Failure("Su partido político ya tiene un candidato asignado a este puesto electivo.");
        }

        // 5. No Duplicidad de Candidaturas en el mismo partido
        var existingCandidateAssignment = activeAssignments.FirstOrDefault(a => a.NominatingPartyId == partyId && a.CandidateId == dto.CandidateId);
        if (existingCandidateAssignment != null)
        {
            return Result<CandidateOfficeAssignmentDto>.Failure("Este candidato ya tiene una asignación activa en su partido político.");
        }

        // 6. Validar tipo de candidatura y alianzas
        CandidacyType candidacyType;
        int? allianceId = null;
        int? originAssignmentId = null;

        if (candidate.PoliticalPartyId == partyId)
        {
            candidacyType = CandidacyType.Own;
        }
        else
        {
            candidacyType = CandidacyType.Ally;

            // Alianza Aceptada Vigente
            var alliances = await _politicalAllianceRepository.GetAllAsync();
            var alliance = alliances.FirstOrDefault(a => a.IsActive && a.Status == AllianceStatus.Accepted &&
                ((a.RequestingPartyId == partyId && a.ReceivingPartyId == candidate.PoliticalPartyId) ||
                 (a.RequestingPartyId == candidate.PoliticalPartyId && a.ReceivingPartyId == partyId)));

            if (alliance == null)
            {
                return Result<CandidateOfficeAssignmentDto>.Failure("No existe una alianza activa vigente con el partido de origen de este candidato.");
            }

            allianceId = alliance.Id;

            // Asignación propia en origen para el mismo puesto
            var originAssignment = activeAssignments.FirstOrDefault(a => a.NominatingPartyId == candidate.PoliticalPartyId && 
                                                                        a.CandidateId == candidate.Id && 
                                                                        a.CandidacyType == CandidacyType.Own);
            if (originAssignment == null)
            {
                return Result<CandidateOfficeAssignmentDto>.Failure("Este candidato aliado no tiene un puesto asignado en su partido de origen.");
            }

            if (originAssignment.ElectiveOfficeId != dto.ElectiveOfficeId)
            {
                return Result<CandidateOfficeAssignmentDto>.Failure("Este candidato en su partido de origen aspira a un puesto diferente al seleccionado.");
            }

            originAssignmentId = originAssignment.Id;
        }

        // Crear asignación
        var newAssignment = new CandidateOfficeAssignment
        {
            NominatingPartyId = partyId,
            CandidateId = dto.CandidateId,
            ElectiveOfficeId = dto.ElectiveOfficeId,
            CandidacyType = candidacyType,
            PoliticalAllianceId = allianceId,
            OriginAssignmentId = originAssignmentId,
            IsActive = true,
            AssignedAt = DateTime.UtcNow
        };

        await _candidateOfficeAssignmentRepository.AddAsync(newAssignment);
        await _unitOfWork.SaveChangesAsync();

        var parties = await _politicalPartyRepository.GetAllAsync();
        var nominatingParty = parties.FirstOrDefault(p => p.Id == partyId);

        var resultDto = new CandidateOfficeAssignmentDto
        {
            Id = newAssignment.Id,
            NominatingPartyId = newAssignment.NominatingPartyId,
            NominatingPartyName = nominatingParty?.Name ?? "Desconocido",
            NominatingPartyAcronym = nominatingParty?.Acronym ?? "DESC",
            CandidateId = newAssignment.CandidateId,
            CandidateFullName = $"{candidate.FirstName} {candidate.LastName}",
            CandidatePhotoUrl = candidate.PhotoUrl,
            ElectiveOfficeId = newAssignment.ElectiveOfficeId,
            ElectiveOfficeName = office.Name,
            CandidacyType = newAssignment.CandidacyType,
            PoliticalAllianceId = newAssignment.PoliticalAllianceId,
            OriginAssignmentId = newAssignment.OriginAssignmentId,
            IsActive = newAssignment.IsActive,
            AssignedAt = newAssignment.AssignedAt
        };

        return Result<CandidateOfficeAssignmentDto>.Success(resultDto);
    }

    public async Task<Result> RemoveAssignmentAsync(int assignmentId, int partyId)
    {
        // 1. Elección Activa (Congelación)
        var activeElection = await _electionRepository.GetActiveElectionAsync();
        if (activeElection != null)
        {
            return Result.Failure("No se pueden gestionar asignaciones de candidatos mientras exista una elección activa en el sistema.");
        }

        var assignment = await _candidateOfficeAssignmentRepository.GetByIdAsync(assignmentId);
        if (assignment == null || !assignment.IsActive)
        {
            return Result.Failure("La asignación seleccionada no existe o está inactiva.");
        }

        if (assignment.NominatingPartyId != partyId)
        {
            return Result.Failure("Su partido político no tiene permisos para revocar esta asignación.");
        }

        // 2. Integridad de Datos en Revocación (Own no puede borrarse si es usada por Ally)
        if (assignment.CandidacyType == CandidacyType.Own)
        {
            var allAssignments = await _candidateOfficeAssignmentRepository.GetAllAsync();
            var isUsedByAlly = allAssignments.Any(a => a.IsActive && 
                                                      a.CandidacyType == CandidacyType.Ally && 
                                                      a.OriginAssignmentId == assignmentId);
            if (isUsedByAlly)
            {
                return Result.Failure("No se puede eliminar esta asignación porque existen partidos aliados que tienen postulaciones activas basadas en ella.");
            }
        }

        assignment.IsActive = false;
        assignment.RemovedAt = DateTime.UtcNow;

        await _candidateOfficeAssignmentRepository.UpdateAsync(assignmentId, assignment);
        await _unitOfWork.SaveChangesAsync();

        return Result.Success();
    }
}
