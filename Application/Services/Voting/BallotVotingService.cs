using Application.Dtos.Elector;
using Application.Interfaces.Voting;
using Domain.Entities;
using Domain.Enums;
using Domain.Interfaces;

namespace Application.Services.Voting;

public class BallotVotingService : IBallotVotingService
{
    private readonly IElectionRepository _electionRepository;
    private readonly IElectiveOfficeRepository _electiveOfficeRepository;
    private readonly ICandidateOfficeAssignmentRepository _candidateOfficeAssignmentRepository;
    private readonly ICandidateRepository _candidateRepository;
    private readonly IPoliticalPartyRepository _politicalPartyRepository;
    private readonly IAnonymousBallotRepository _anonymousBallotRepository;
    private readonly IVoteRepository _voteRepository;
    private readonly IElectionParticipationRepository _electionParticipationRepository;
    private readonly IAnonymousTokenProvider _anonymousTokenProvider;
    private readonly IUnitOfWork _unitOfWork;

    public BallotVotingService(
        IElectionRepository electionRepository,
        IElectiveOfficeRepository electiveOfficeRepository,
        ICandidateOfficeAssignmentRepository candidateOfficeAssignmentRepository,
        ICandidateRepository candidateRepository,
        IPoliticalPartyRepository politicalPartyRepository,
        IAnonymousBallotRepository anonymousBallotRepository,
        IVoteRepository voteRepository,
        IElectionParticipationRepository electionParticipationRepository,
        IAnonymousTokenProvider anonymousTokenProvider,
        IUnitOfWork unitOfWork)
    {
        _electionRepository = electionRepository;
        _electiveOfficeRepository = electiveOfficeRepository;
        _candidateOfficeAssignmentRepository = candidateOfficeAssignmentRepository;
        _candidateRepository = candidateRepository;
        _politicalPartyRepository = politicalPartyRepository;
        _anonymousBallotRepository = anonymousBallotRepository;
        _voteRepository = voteRepository;
        _electionParticipationRepository = electionParticipationRepository;
        _anonymousTokenProvider = anonymousTokenProvider;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<string>> StartBallotAsync(int citizenId)
    {
        var activeElection = await _electionRepository.GetActiveElectionAsync();
        if (activeElection == null)
        {
            return Result<string>.Failure("No hay ningún proceso electoral activo en este momento.");
        }

        var participations = await _electionParticipationRepository.GetAllAsync();
        var participation = participations.FirstOrDefault(p => p.CitizenId == citizenId && p.ElectionId == activeElection.Id);
        if (participation == null || !participation.CodeValidated || participation.VotingCompleted)
        {
            return Result<string>.Failure("El ciudadano no está autorizado para iniciar una boleta electoral.");
        }

        var ballot = new AnonymousBallot
        {
            Id = Guid.NewGuid().ToString("N"),
            ElectionId = activeElection.Id,
            AnonymousTokenHash = _anonymousTokenProvider.GenerateTokenHash(),
            Status = BallotStatus.Pending,
            CreatedAt = DateTime.UtcNow
        };

        await _anonymousBallotRepository.AddAsync(ballot);
        await _unitOfWork.SaveChangesAsync();
        return Result<string>.Success(ballot.Id);
    }

    public async Task<Result<List<ElectorOfficeDto>>> GetAvailableOfficesAsync(int citizenId, string ballotId)
    {
        var activeElection = await _electionRepository.GetActiveElectionAsync();
        if (activeElection == null)
        {
            return Result<List<ElectorOfficeDto>>.Failure("No hay ningún proceso electoral activo en este momento.");
        }

        var allOffices = await _electiveOfficeRepository.GetAllAsync();
        var activeOffices = allOffices.Where(o => o.IsActive).ToList();

        var allAssignments = await _candidateOfficeAssignmentRepository.GetAllAsync();
        var activeAssignments = allAssignments.Where(a => a.IsActive).ToList();

        var allCandidates = await _candidateRepository.GetAllAsync();
        var activeCandidates = allCandidates.Where(c => c.IsActive).ToDictionary(c => c.Id);

        var allParties = await _politicalPartyRepository.GetAllAsync();
        var activeParties = allParties.Where(p => p.IsActive).ToDictionary(p => p.Id);

        var ballots = await _anonymousBallotRepository.GetAllAsync();
        var ballot = ballots.FirstOrDefault(b => b.Id == ballotId && b.ElectionId == activeElection.Id && b.Status == BallotStatus.Pending);
        if (ballot == null)
        {
            return Result<List<ElectorOfficeDto>>.Failure("No se encontró una boleta electoral válida para esta sesión.");
        }

        var allVotes = await _voteRepository.GetAllAsync();
        var ballotVotes = allVotes.Where(v => v.AnonymousBallotId == ballot.Id).ToList();

        var result = new List<ElectorOfficeDto>();

        foreach (var office in activeOffices)
        {
            var officeAssignments = activeAssignments
                .Where(a => a.ElectiveOfficeId == office.Id && 
                            activeCandidates.ContainsKey(a.CandidateId) && 
                            activeParties.ContainsKey(a.NominatingPartyId))
                .ToList();

            var partiesCount = officeAssignments.Select(a => a.NominatingPartyId).Distinct().Count();
            var candidatesCount = officeAssignments.Select(a => a.CandidateId).Distinct().Count();

            var hasVoted = ballotVotes.Any(v => v.ElectiveOfficeId == office.Id);

            result.Add(new ElectorOfficeDto
            {
                Id = office.Id,
                Name = office.Name,
                Description = office.Description,
                PartiesCount = partiesCount,
                CandidatesCount = candidatesCount,
                IsVoted = hasVoted
            });
        }

        return Result<List<ElectorOfficeDto>>.Success(result);
    }

    public async Task<Result<ElectorOfficeDetailsDto>> GetOfficeDetailsForVotingAsync(int citizenId, string ballotId, int officeId)
    {
        var activeElection = await _electionRepository.GetActiveElectionAsync();
        if (activeElection == null)
        {
            return Result<ElectorOfficeDetailsDto>.Failure("No hay ningún proceso electoral activo en este momento.");
        }

        var office = await _electiveOfficeRepository.GetByIdAsync(officeId);
        if (office == null || !office.IsActive)
        {
            return Result<ElectorOfficeDetailsDto>.Failure("El puesto electivo seleccionado no existe o no se encuentra activo.");
        }

        var ballots = await _anonymousBallotRepository.GetAllAsync();
        var ballot = ballots.FirstOrDefault(b => b.Id == ballotId && b.ElectionId == activeElection.Id && b.Status == BallotStatus.Pending);

        if (ballot == null)
        {
            return Result<ElectorOfficeDetailsDto>.Failure("No se encontró una boleta electoral válida para esta sesión.");
        }

        var allAssignments = await _candidateOfficeAssignmentRepository.GetAllAsync();
        var officeAssignments = allAssignments.Where(a => a.ElectiveOfficeId == officeId && a.IsActive).ToList();

        var allCandidates = await _candidateRepository.GetAllAsync();
        var activeCandidates = allCandidates.Where(c => c.IsActive).ToDictionary(c => c.Id);

        var allParties = await _politicalPartyRepository.GetAllAsync();
        var activeParties = allParties.Where(p => p.IsActive).ToDictionary(p => p.Id);

        var candidatesList = new List<ElectorCandidateDto>();
        foreach (var assignment in officeAssignments)
        {
            if (activeCandidates.TryGetValue(assignment.CandidateId, out var candidate) && 
                activeParties.TryGetValue(assignment.NominatingPartyId, out var party))
            {
                candidatesList.Add(new ElectorCandidateDto
                {
                    AssignmentId = assignment.Id,
                    CandidateId = candidate.Id,
                    CandidateName = $"{candidate.FirstName} {candidate.LastName}",
                    PhotoUrl = candidate.PhotoUrl,
                    PartyId = party.Id,
                    PartyName = party.Name,
                    PartyLogoUrl = party.LogoUrl
                });
            }
        }

        var allVotes = await _voteRepository.GetAllAsync();
        var existingVote = allVotes.FirstOrDefault(v => v.AnonymousBallotId == ballot.Id && v.ElectiveOfficeId == officeId);

        int? selectedAssignmentId = null;
        if (existingVote != null)
        {
            if (existingVote.IsNoneOption)
            {
                selectedAssignmentId = -1;
            }
            else
            {
                var matchedAssignment = officeAssignments.FirstOrDefault(a => 
                    a.CandidateId == existingVote.CandidateId && 
                    a.NominatingPartyId == existingVote.PoliticalPartyId);

                if (matchedAssignment != null)
                {
                    selectedAssignmentId = matchedAssignment.Id;
                }
            }
        }

        var detailsDto = new ElectorOfficeDetailsDto
        {
            OfficeId = office.Id,
            OfficeName = office.Name,
            OfficeDescription = office.Description,
            Candidates = candidatesList,
            SelectedAssignmentId = selectedAssignmentId
        };

        return Result<ElectorOfficeDetailsDto>.Success(detailsDto);
    }

    public async Task<Result> SaveVoteAsync(int citizenId, string ballotId, int officeId, int? selectedAssignmentId)
    {
        var activeElection = await _electionRepository.GetActiveElectionAsync();
        if (activeElection == null)
        {
            return Result.Failure("No hay ningún proceso electoral activo en este momento.");
        }

        var participations = await _electionParticipationRepository.GetAllAsync();
        var participation = participations.FirstOrDefault(p => p.CitizenId == citizenId && p.ElectionId == activeElection.Id);
        if (participation == null)
        {
            return Result.Failure("No se encontró registro de participación iniciado para este ciudadano.");
        }

        if (participation.VotingCompleted)
        {
            return Result.Failure("Usted ya ha completado su votación para este proceso electoral y no puede modificar sus selecciones.");
        }

        var ballots = await _anonymousBallotRepository.GetAllAsync();
        var ballot = ballots.FirstOrDefault(b => b.Id == ballotId && b.ElectionId == activeElection.Id && b.Status == BallotStatus.Pending);

        if (ballot == null)
        {
            return Result.Failure("No se encontró una boleta electoral válida para esta sesión.");
        }

        var allVotes = await _voteRepository.GetAllAsync();
        var existingVote = allVotes.FirstOrDefault(v => v.AnonymousBallotId == ballot.Id && v.ElectiveOfficeId == officeId);

        if (selectedAssignmentId == -1)
        {
            if (existingVote != null)
            {
                existingVote.CandidateId = null;
                existingVote.PoliticalPartyId = null;
                existingVote.IsNoneOption = true;
                existingVote.SelectedAt = DateTime.UtcNow;
                await _voteRepository.UpdateAsync(existingVote.Id, existingVote);
            }
            else
            {
                var newVote = new Vote
                {
                    AnonymousBallotId = ballot.Id,
                    ElectionId = activeElection.Id,
                    ElectiveOfficeId = officeId,
                    CandidateId = null,
                    PoliticalPartyId = null,
                    IsNoneOption = true,
                    SelectedAt = DateTime.UtcNow
                };
                await _voteRepository.AddAsync(newVote);
            }
        }
        else if (selectedAssignmentId.HasValue)
        {
            var assignment = await _candidateOfficeAssignmentRepository.GetByIdAsync(selectedAssignmentId.Value);
            if (assignment == null || !assignment.IsActive || assignment.ElectiveOfficeId != officeId)
            {
                return Result.Failure("La postulación del candidato seleccionado no es válida.");
            }

            if (existingVote != null)
            {
                existingVote.CandidateId = assignment.CandidateId;
                existingVote.PoliticalPartyId = assignment.NominatingPartyId;
                existingVote.IsNoneOption = false;
                existingVote.SelectedAt = DateTime.UtcNow;
                await _voteRepository.UpdateAsync(existingVote.Id, existingVote);
            }
            else
            {
                var newVote = new Vote
                {
                    AnonymousBallotId = ballot.Id,
                    ElectionId = activeElection.Id,
                    ElectiveOfficeId = officeId,
                    CandidateId = assignment.CandidateId,
                    PoliticalPartyId = assignment.NominatingPartyId,
                    IsNoneOption = false,
                    SelectedAt = DateTime.UtcNow
                };
                await _voteRepository.AddAsync(newVote);
            }
        }
        else
        {
            return Result.Failure("Debe seleccionar un candidato antes de votar.");
        }

        await _unitOfWork.SaveChangesAsync();
        return Result.Success();
    }
}
