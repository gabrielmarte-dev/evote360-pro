using Application.Dtos.ElectiveOffice;
using Application.Interfaces;
using Domain.Entities;
using Domain.Interfaces;

namespace Application.Services;

public class ElectiveOfficeService : IElectiveOfficeService
{
    private readonly IElectiveOfficeRepository _electiveOfficeRepository;
    private readonly ICandidateOfficeAssignmentRepository _candidateOfficeAssignmentRepository;
    private readonly IVoteRepository _voteRepository;
    private readonly IElectionRepository _electionRepository;
    private readonly IUnitOfWork _unitOfWork;

    public ElectiveOfficeService(
        IElectiveOfficeRepository electiveOfficeRepository,
        ICandidateOfficeAssignmentRepository candidateOfficeAssignmentRepository,
        IVoteRepository voteRepository,
        IElectionRepository electionRepository,
        IUnitOfWork unitOfWork)
    {
        _electiveOfficeRepository = electiveOfficeRepository;
        _candidateOfficeAssignmentRepository = candidateOfficeAssignmentRepository;
        _voteRepository = voteRepository;
        _electionRepository = electionRepository;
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
        // Validar que no exista otro puesto activo con el mismo nombre
        var offices = await _electiveOfficeRepository.GetAllAsync();
        bool nameExists = offices.Any(o => o.IsActive && o.Name.Trim().Equals(dto.Name.Trim(), StringComparison.OrdinalIgnoreCase));
        if (nameExists)
        {
            return Result<ElectiveOfficeDto>.Failure("Ya existe un puesto electivo activo con este nombre.");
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
        var office = await _electiveOfficeRepository.GetByIdAsync(id);
        if (office == null)
        {
            return Result<ElectiveOfficeDto>.Failure("El puesto electivo no existe.");
        }

        // Validar si el nombre está cambiando y si el puesto ya registra votos o hay una elección activa
        bool nameChanging = !office.Name.Equals(dto.Name.Trim(), StringComparison.OrdinalIgnoreCase);
        if (nameChanging)
        {
            var activeElection = await _electionRepository.GetActiveElectionAsync();
            if (activeElection != null)
            {
                return Result<ElectiveOfficeDto>.Failure("No se puede modificar el nombre de este puesto electivo porque ya fue utilizado en una elección o hay una elección activa.");
            }

            var votes = await _voteRepository.GetAllAsync();
            bool hasVotes = votes.Any(v => v.ElectiveOfficeId == id);
            if (hasVotes)
            {
                return Result<ElectiveOfficeDto>.Failure("No se puede modificar el nombre de este puesto electivo porque ya fue utilizado en una elección.");
            }

            // Validar que no exista otro puesto activo con el mismo nombre
            var offices = await _electiveOfficeRepository.GetAllAsync();
            bool nameExists = offices.Any(o => o.Id != id && o.IsActive && o.Name.Trim().Equals(dto.Name.Trim(), StringComparison.OrdinalIgnoreCase));
            if (nameExists)
            {
                return Result<ElectiveOfficeDto>.Failure("Ya existe un puesto electivo activo con este nombre.");
            }
        }

        // Si se intenta desactivar, validar que no tenga candidatos activos asignados
        bool deactivating = office.IsActive && !dto.IsActive;
        if (deactivating)
        {
            var assignments = await _candidateOfficeAssignmentRepository.GetAllAsync();
            bool hasActiveCandidates = assignments.Any(a => a.ElectiveOfficeId == id && a.IsActive);
            if (hasActiveCandidates)
            {
                return Result<ElectiveOfficeDto>.Failure("No se puede desactivar este puesto electivo porque tiene candidatos asignados.");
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
        var office = await _electiveOfficeRepository.GetByIdAsync(id);
        if (office == null)
        {
            return Result.Failure("El puesto electivo no existe.");
        }

        // Validar que el puesto no tenga candidatos activos asignados
        var assignments = await _candidateOfficeAssignmentRepository.GetAllAsync();
        bool hasActiveCandidates = assignments.Any(a => a.ElectiveOfficeId == id && a.IsActive);
        if (hasActiveCandidates)
        {
            return Result.Failure("No se puede desactivar este puesto electivo porque tiene candidatos asignados.");
        }

        await _electiveOfficeRepository.DeleteLogicalAsync(id, office);
        await _unitOfWork.SaveChangesAsync();

        return Result.Success();
    }
}
