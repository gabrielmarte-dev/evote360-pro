using Application.Dtos.Citizen;
using Application.Dtos.Elector;
using Application.Interfaces.Voting;
using Application.Interfaces.Voting.Verification;
using Domain.Entities;
using Domain.Interfaces;

namespace Application.Services.Voting;

public class ElectorService : IElectorService
{
    private readonly ICitizenRepository _citizenRepository;
    private readonly IElectionRepository _electionRepository;
    private readonly IElectionParticipationRepository _electionParticipationRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IDocumentVerificationService _documentVerificationService;
    private readonly IOtpService _otpService;
    private readonly IBallotVotingService _ballotVotingService;
    private readonly IVotingFinalizationService _votingFinalizationService;

    public ElectorService(
        ICitizenRepository citizenRepository,
        IElectionRepository electionRepository,
        IElectionParticipationRepository electionParticipationRepository,
        IUnitOfWork unitOfWork,
        IDocumentVerificationService documentVerificationService,
        IOtpService otpService,
        IBallotVotingService ballotVotingService,
        IVotingFinalizationService votingFinalizationService)
    {
        _citizenRepository = citizenRepository;
        _electionRepository = electionRepository;
        _electionParticipationRepository = electionParticipationRepository;
        _unitOfWork = unitOfWork;
        _documentVerificationService = documentVerificationService;
        _otpService = otpService;
        _ballotVotingService = ballotVotingService;
        _votingFinalizationService = votingFinalizationService;
    }

    public async Task<Result<CitizenDto>> VerifyElectorDocumentAsync(string identityDocumentNumber)
    {
        var activeElection = await _electionRepository.GetActiveElectionAsync();
        if (activeElection == null)
        {
            return Result<CitizenDto>.Failure("No hay ningún proceso electoral en estos momentos.");
        }

        var citizen = await _citizenRepository.GetByIdentDocumentAsync(FormatId(identityDocumentNumber));
        Console.WriteLine("Aqui" + FormatId(identityDocumentNumber));
        if (citizen == null)
        {
            return Result<CitizenDto>.Failure("No existe un ciudadano registrado con este número de documento.");
        }

        if (!citizen.IsActive)
        {
            return Result<CitizenDto>.Failure("Este ciudadano se encuentra inactivo y no puede participar en el proceso de votación.");
        }

        var participations = await _electionParticipationRepository.GetAllAsync();
        var participation = participations.FirstOrDefault(p => p.CitizenId == citizen.Id && p.ElectionId == activeElection.Id);

        if (participation != null && participation.VotingCompleted)
        {
            return Result<CitizenDto>.Failure("Ya ha ejercido su derecho al voto.");
        }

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

    public Task<Result> ValidateOcrAsync(int citizenId, byte[] imageBytes)
        => _documentVerificationService.ValidateOcrAsync(citizenId, imageBytes);

    public Task<Result> SendOtpAsync(int citizenId)
        => _otpService.SendOtpAsync(citizenId);

    public Task<Result> ValidateOtpAsync(int citizenId, string code)
        => _otpService.ValidateOtpAsync(citizenId, code);

    public Task<Result<string>> StartBallotAsync(int citizenId)
        => _ballotVotingService.StartBallotAsync(citizenId);

    public Task<Result<List<ElectorOfficeDto>>> GetAvailableOfficesAsync(int citizenId, string ballotId)
        => _ballotVotingService.GetAvailableOfficesAsync(citizenId, ballotId);

    public Task<Result<ElectorOfficeDetailsDto>> GetOfficeDetailsForVotingAsync(int citizenId, string ballotId, int officeId)
        => _ballotVotingService.GetOfficeDetailsForVotingAsync(citizenId, ballotId, officeId);

    public Task<Result> SaveVoteAsync(int citizenId, string ballotId, int officeId, int? selectedAssignmentId)
        => _ballotVotingService.SaveVoteAsync(citizenId, ballotId, officeId, selectedAssignmentId);

    public Task<Result> FinalizeVotingAsync(int citizenId, string ballotId)
        => _votingFinalizationService.FinalizeVotingAsync(citizenId, ballotId);

    private string FormatId(string id)
    {
        string formatId = id.Trim();
        if (string.IsNullOrWhiteSpace(formatId) || formatId.Length != 11)
            return formatId;

        return $"{formatId.Substring(0, 3)}-{formatId.Substring(3, 7)}-{formatId.Substring(10, 1)}";
    }
}
