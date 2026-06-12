using Application.Common;
using Application.Dtos.Election;
using Application.Interfaces;
using Domain.Entities;
using Domain.Enums;
using Domain.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Application.Services;

public class ElectionService : IElectionService
{
    private readonly IElectionRepository _electionRepository;
    private readonly IElectiveOfficeRepository _electiveOfficeRepository;
    private readonly IPoliticalPartyRepository _politicalPartyRepository;
    private readonly ICandidateOfficeAssignmentRepository _candidateOfficeAssignmentRepository;
    private readonly IUnitOfWork _unitOfWork;

    public ElectionService(
        IElectionRepository electionRepository,
        IElectiveOfficeRepository electiveOfficeRepository,
        IPoliticalPartyRepository politicalPartyRepository,
        ICandidateOfficeAssignmentRepository candidateOfficeAssignmentRepository,
        IUnitOfWork unitOfWork)
    {
        _electionRepository = electionRepository;
        _electiveOfficeRepository = electiveOfficeRepository;
        _politicalPartyRepository = politicalPartyRepository;
        _candidateOfficeAssignmentRepository = candidateOfficeAssignmentRepository;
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
        // 1. Validar que no exista ninguna otra elección activa en el sistema
        var activeElection = await _electionRepository.GetActiveElectionAsync();
        if (activeElection != null)
        {
            return Result<ElectionDto>.Failure("No se puede crear una nueva elección porque ya existe una elección activa en el sistema.");
        }

        // 2. Debe existir al menos un puesto electivo activo
        var offices = await _electiveOfficeRepository.GetAllAsync();
        var activeOffices = offices.Where(o => o.IsActive).ToList();
        if (activeOffices.Count == 0)
        {
            return Result<ElectionDto>.Failure("No hay puestos electivos activos para realizar una elección.");
        }

        // 3. Deben existir al menos dos partidos políticos activos
        var parties = await _politicalPartyRepository.GetAllAsync();
        var activeParties = parties.Where(p => p.IsActive).ToList();
        if (activeParties.Count < 2)
        {
            return Result<ElectionDto>.Failure("No hay suficientes partidos políticos para realizar una elección.");
        }

        // 4. Cada partido político activo debe tener candidatos activos asignados para todos los puestos electivos activos
        var assignments = await _candidateOfficeAssignmentRepository.GetAllAsync();
        var activeAssignments = assignments.Where(a => a.IsActive).ToList();

        foreach (var party in activeParties)
        {
            var partyAssignments = activeAssignments.Where(a => a.NominatingPartyId == party.Id).ToList();
            var missingOfficeNames = new List<string>();

            foreach (var office in activeOffices)
            {
                bool isAssigned = partyAssignments.Any(a => a.ElectiveOfficeId == office.Id);
                if (!isAssigned)
                {
                    missingOfficeNames.Add(office.Name);
                }
            }

            if (missingOfficeNames.Count > 0)
            {
                string missingList = string.Join(", ", missingOfficeNames);
                return Result<ElectionDto>.Failure($"El partido político {party.Name} ({party.Acronym}) no tiene candidatos registrados para los siguientes puestos electivos: {missingList}.");
            }
        }

        // 5. Crear la nueva elección en estado Pendiente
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

        election.Status = ElectionStatus.Active;
        election.ActivatedAt = DateTime.UtcNow;

        await _electionRepository.UpdateAsync(id, election);
        await _unitOfWork.SaveChangesAsync();

        return Result.Success();
    }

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
}
