using Application.Dtos.ElectiveOffice;
using Application.Interfaces.Elections;
using Domain.Entities;
using Domain.Interfaces;
using Domain.Interfaces.Generic;
using Domain.Enums;

namespace Application.Services.Elections;

public class ElectiveOfficeService : IElectiveOfficeService
{
    private readonly IElectiveOfficeRepository _electiveOfficeRepository;
    private readonly ICandidateOfficeAssignmentRepository _candidateOfficeAssignmentRepository;
    private readonly IVoteRepository _voteRepository;
    private readonly IElectionRepository _electionRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IGenericRepository<ElectionOfficeParticipation> _electionOfficeParticipationRepository;

    public ElectiveOfficeService(
        IElectiveOfficeRepository electiveOfficeRepository,
        ICandidateOfficeAssignmentRepository candidateOfficeAssignmentRepository,
        IVoteRepository voteRepository,
        IElectionRepository electionRepository,
        IGenericRepository<ElectionOfficeParticipation> electionOfficeParticipationRepository,
        IUnitOfWork unitOfWork)
    {
        _electiveOfficeRepository = electiveOfficeRepository;
        _candidateOfficeAssignmentRepository = candidateOfficeAssignmentRepository;
        _voteRepository = voteRepository;
        _electionRepository = electionRepository;
        _electionOfficeParticipationRepository = electionOfficeParticipationRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<IReadOnlyList<ElectiveOfficeDto>> GetAllOfficesAsync()
    {
        var offices = await _electiveOfficeRepository.GetAllAsync();
        return offices.Select(o => new ElectiveOfficeDto
        {
            Id = o.Id,
            Name = o.Name,
            Description = o.Description,
            IsActive = o.IsActive,
            CreatedAt = o.CreatedAt,
            UpdatedAt = o.UpdatedAt
        }).ToList();
    }

    public async Task<Result<ElectiveOfficeDto>> GetOfficeByIdAsync(int id)
    {
        var office = await _electiveOfficeRepository.GetByIdAsync(id);
        if (office == null)
        {
            return Result<ElectiveOfficeDto>.Failure("El puesto electivo no existe.");
        }

        var dto = new ElectiveOfficeDto
        {
            Id = office.Id,
            Name = office.Name,
            Description = office.Description,
            IsActive = office.IsActive,
            CreatedAt = office.CreatedAt,
            UpdatedAt = office.UpdatedAt
        };

        return Result<ElectiveOfficeDto>.Success(dto);
    }

    public async Task<Result<ElectiveOfficeDto>> CreateOfficeAsync(CreateElectiveOfficeDto dto)
    {
        var activeElection = await _electionRepository.GetActiveElectionAsync();
        if (activeElection != null)
        {
            return Result<ElectiveOfficeDto>.Failure("No se puede crear un puesto electivo mientras exista una elección activa.");
        }

        var offices = await _electiveOfficeRepository.GetAllAsync();
        bool nameExists = offices.Any(o => o.Name.Trim().Equals(dto.Name.Trim(), StringComparison.OrdinalIgnoreCase));
        if (nameExists)
        {
            return Result<ElectiveOfficeDto>.Failure("Ya existe un puesto electivo registrado con este nombre.");
        }

        var office = new ElectiveOffice
        {
            Name = dto.Name.Trim(),
            Description = dto.Description.Trim(),
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        await _electiveOfficeRepository.AddAsync(office);
        await _unitOfWork.SaveChangesAsync();

        var resultDto = new ElectiveOfficeDto
        {
            Id = office.Id,
            Name = office.Name,
            Description = office.Description,
            IsActive = office.IsActive,
            CreatedAt = office.CreatedAt,
            UpdatedAt = office.UpdatedAt
        };

        return Result<ElectiveOfficeDto>.Success(resultDto);
    }

    public async Task<Result<ElectiveOfficeDto>> UpdateOfficeAsync(int id, UpdateElectiveOfficeDto dto)
    {
        var activeElection = await _electionRepository.GetActiveElectionAsync();
        if (activeElection != null)
        {
            return Result<ElectiveOfficeDto>.Failure("No se puede editar un puesto electivo mientras exista una elección activa.");
        }

        var office = await _electiveOfficeRepository.GetByIdAsync(id);
        if (office == null)
        {
            return Result<ElectiveOfficeDto>.Failure("El puesto electivo no existe.");
        }

        bool nameChanging = !office.Name.Equals(dto.Name.Trim(), StringComparison.OrdinalIgnoreCase);
        if (nameChanging)
        {
            var participations = await _electionOfficeParticipationRepository.GetAllAsync();
            var electionIds = participations.Where(p => p.ElectiveOfficeId == id).Select(p => p.ElectionId).ToHashSet();
            var elections = await _electionRepository.GetAllAsync();
            bool hasParticipated = elections.Any(e => electionIds.Contains(e.Id) &&
                (e.Status == ElectionStatus.Active || e.Status == ElectionStatus.Finished));
            if (!hasParticipated)
            {
                var votes = await _voteRepository.GetAllAsync();
                hasParticipated = votes.Any(v => v.ElectiveOfficeId == id);
            }
            if (hasParticipated)
            {
                return Result<ElectiveOfficeDto>.Failure("No se puede modificar el nombre de este puesto electivo porque ya fue utilizado en una elección.");
            }

            var offices = await _electiveOfficeRepository.GetAllAsync();
            bool nameExists = offices.Any(o => o.Id != id && o.Name.Trim().Equals(dto.Name.Trim(), StringComparison.OrdinalIgnoreCase));
            if (nameExists)
            {
                return Result<ElectiveOfficeDto>.Failure("Ya existe un puesto electivo registrado con este nombre.");
            }
        }

        bool deactivating = office.IsActive && !dto.IsActive;
        if (deactivating)
        {
            var assignments = await _candidateOfficeAssignmentRepository.GetAllAsync();
            bool hasActiveCandidates = assignments.Any(a => a.ElectiveOfficeId == id && a.IsActive);
            if (hasActiveCandidates)
            {
                return Result<ElectiveOfficeDto>.Failure("No se puede desactivar este puesto electivo porque tiene candidatos activos asignados.");
            }
        }

        office.Name = dto.Name.Trim();
        office.Description = dto.Description.Trim();
        office.IsActive = dto.IsActive;
        office.UpdatedAt = DateTime.UtcNow;

        await _electiveOfficeRepository.UpdateAsync(id, office);
        await _unitOfWork.SaveChangesAsync();

        var resultDto = new ElectiveOfficeDto
        {
            Id = office.Id,
            Name = office.Name,
            Description = office.Description,
            IsActive = office.IsActive,
            CreatedAt = office.CreatedAt,
            UpdatedAt = office.UpdatedAt
        };

        return Result<ElectiveOfficeDto>.Success(resultDto);
    }

    public async Task<Result> DeleteLogicalAsync(int id)
    {
        var activeElection = await _electionRepository.GetActiveElectionAsync();
        if (activeElection != null)
        {
            return Result.Failure("No se pueden modificar puestos electivos mientras exista una elección activa.");
        }

        var office = await _electiveOfficeRepository.GetByIdAsync(id);
        if (office == null)
        {
            return Result.Failure("El puesto electivo no existe.");
        }

        var assignments = await _candidateOfficeAssignmentRepository.GetAllAsync();
        bool hasActiveCandidates = assignments.Any(a => a.ElectiveOfficeId == id && a.IsActive);
        if (hasActiveCandidates)
        {
            return Result.Failure("No se puede desactivar este puesto electivo porque tiene candidatos activos asignados.");
        }

        await _electiveOfficeRepository.DeleteLogicalAsync(id, office);
        await _unitOfWork.SaveChangesAsync();

        return Result.Success();
    }
}
