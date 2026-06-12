using Application.Common;
using Application.Dtos.Citizen;
using Application.Interfaces;
using Domain.Entities;
using Domain.Enums;
using Domain.Interfaces;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace Application.Services;

public class ElectorService : IElectorService
{
    private readonly ICitizenRepository _citizenRepository;
    private readonly IElectionRepository _electionRepository;
    private readonly IElectionParticipationRepository _electionParticipationRepository;
    private readonly IUnitOfWork _unitOfWork;

    public ElectorService(
        ICitizenRepository citizenRepository,
        IElectionRepository electionRepository,
        IElectionParticipationRepository electionParticipationRepository,
        IUnitOfWork unitOfWork)
    {
        _citizenRepository = citizenRepository;
        _electionRepository = electionRepository;
        _electionParticipationRepository = electionParticipationRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<CitizenDto>> VerifyElectorDocumentAsync(string identityDocumentNumber)
    {
        // 1. Verificar si existe una elección activa en el sistema
        var activeElection = await _electionRepository.GetActiveElectionAsync();
        if (activeElection == null)
        {
            return Result<CitizenDto>.Failure("No hay ningún proceso electoral activo en este momento.");
        }

        // 2. Buscar ciudadano
        var citizen = await _citizenRepository.GetByIdentDocumentAsync(identityDocumentNumber.Trim());
        if (citizen == null)
        {
            return Result<CitizenDto>.Failure("El número de documento ingresado no pertenece a un ciudadano registrado en el padrón.");
        }

        // 3. Verificar si está activo
        if (!citizen.IsActive)
        {
            return Result<CitizenDto>.Failure("El ciudadano se encuentra inactivo y no puede participar en la votación.");
        }

        // 4. Verificar si ya votó en la elección activa
        var participations = await _electionParticipationRepository.GetAllAsync();
        var participation = participations.FirstOrDefault(p => p.CitizenId == citizen.Id && p.ElectionId == activeElection.Id);

        if (participation != null && participation.VotingCompleted)
        {
            return Result<CitizenDto>.Failure("Usted ya ha completado su votación para este proceso electoral.");
        }

        // 5. Si no existe registro de participación, creamos uno nuevo
        if (participation == null)
        {
            participation = new ElectionParticipation
            {
                CitizenId = citizen.Id,
                ElectionId = activeElection.Id,
                OcrValidated = false,
                CodeValidated = false,
                VotingCompleted = false,
                SummarySent = false,
                StartedAt = DateTime.UtcNow
            };
            await _electionParticipationRepository.AddAsync(participation);
            await _unitOfWork.SaveChangesAsync();
        }

        var dto = new CitizenDto
        {
            Id = citizen.Id,
            FirstName = citizen.FirstName,
            LastName = citizen.LastName,
            Email = citizen.Email,
            IdentityDocumentNumber = citizen.IdentityDocumentNumber,
            IsActive = citizen.IsActive,
            CreatedAt = citizen.CreatedAt,
            UpdatedAt = citizen.UpdatedAt
        };

        return Result<CitizenDto>.Success(dto);
    }
}
