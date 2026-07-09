using Application.Interfaces.Communications;
using Application.Interfaces.Voting;
using Domain.Enums;
using Domain.Interfaces;

namespace Application.Services.Voting;

public class VotingFinalizationService : IVotingFinalizationService
{
    private readonly ICitizenRepository _citizenRepository;
    private readonly IElectionRepository _electionRepository;
    private readonly IElectionParticipationRepository _electionParticipationRepository;
    private readonly IAnonymousBallotRepository _anonymousBallotRepository;
    private readonly IVoteRepository _voteRepository;
    private readonly ICandidateRepository _candidateRepository;
    private readonly IPoliticalPartyRepository _politicalPartyRepository;
    private readonly IElectiveOfficeRepository _electiveOfficeRepository;
    private readonly IEmailService _emailService;
    private readonly IVotingSummaryBuilder _votingSummaryBuilder;
    private readonly IUnitOfWork _unitOfWork;

    public VotingFinalizationService(
        ICitizenRepository citizenRepository,
        IElectionRepository electionRepository,
        IElectionParticipationRepository electionParticipationRepository,
        IAnonymousBallotRepository anonymousBallotRepository,
        IVoteRepository voteRepository,
        ICandidateRepository candidateRepository,
        IPoliticalPartyRepository politicalPartyRepository,
        IElectiveOfficeRepository electiveOfficeRepository,
        IEmailService emailService,
        IVotingSummaryBuilder votingSummaryBuilder,
        IUnitOfWork unitOfWork)
    {
        _citizenRepository = citizenRepository;
        _electionRepository = electionRepository;
        _electionParticipationRepository = electionParticipationRepository;
        _anonymousBallotRepository = anonymousBallotRepository;
        _voteRepository = voteRepository;
        _candidateRepository = candidateRepository;
        _politicalPartyRepository = politicalPartyRepository;
        _electiveOfficeRepository = electiveOfficeRepository;
        _emailService = emailService;
        _votingSummaryBuilder = votingSummaryBuilder;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result> FinalizeVotingAsync(int citizenId, string ballotId)
    {
        var activeElection = await _electionRepository.GetActiveElectionAsync();
        if (activeElection == null)
        {
            return Result.Failure("No hay ningún proceso electoral en estos momentos.");
        }

        var citizen = await _citizenRepository.GetByIdAsync(citizenId);
        if (citizen == null || !citizen.IsActive)
        {
            return Result.Failure("El ciudadano no existe o se encuentra inactivo.");
        }

        var participations = await _electionParticipationRepository.GetAllAsync();
        var participation = participations.FirstOrDefault(p => p.CitizenId == citizenId && p.ElectionId == activeElection.Id);
        if (participation == null)
        {
            return Result.Failure("No se encontró registro de participación iniciado para este ciudadano.");
        }

        if (participation.VotingCompleted)
        {
            return Result.Failure("Usted ya ha completado su votación para este proceso electoral.");
        }

        var ballots = await _anonymousBallotRepository.GetAllAsync();
        var ballot = ballots.FirstOrDefault(b => b.Id == ballotId && b.ElectionId == activeElection.Id && b.Status == BallotStatus.Pending);
        if (ballot == null)
        {
            return Result.Failure("No se encontró una boleta electoral válida para esta sesión.");
        }

        var allOffices = await _electiveOfficeRepository.GetAllAsync();
        var activeOffices = allOffices.Where(o => o.IsActive).ToList();

        var allVotes = await _voteRepository.GetAllAsync();
        var ballotVotes = allVotes.Where(v => v.AnonymousBallotId == ballot.Id).ToList();

        var unvotedOffices = activeOffices.Where(o => !ballotVotes.Any(v => v.ElectiveOfficeId == o.Id)).ToList();
        if (unvotedOffices.Any())
        {
            var listText = string.Join(", ", unvotedOffices.Select(o => o.Name));
            return Result.Failure($"Debe completar su selección para los siguientes puestos electivos: {listText}.");
        }

        var allCandidates = await _candidateRepository.GetAllAsync();
        var activeCandidates = allCandidates.ToDictionary(c => c.Id);

        var allParties = await _politicalPartyRepository.GetAllAsync();
        var activeParties = allParties.ToDictionary(p => p.Id);

        var summaryText = _votingSummaryBuilder.BuildSummary(activeElection, activeOffices, ballotVotes, activeCandidates, activeParties);

        bool emailSent = false;
        try
        {
            await _emailService.SendVotingSummaryEmailAsync(new Application.Dtos.Email.VotingSummaryEmailDto
            {
                Email = citizen.Email,
                Name = $"{citizen.FirstName} {citizen.LastName}",
                SummaryText = summaryText
            });
            emailSent = true;
        }
        catch (Exception)
        {
            emailSent = false;
        }

        ballot.Status = BallotStatus.Finished;
        ballot.FinalizedAt = DateTime.UtcNow;
        await _anonymousBallotRepository.UpdateAsync(ballot.Id, ballot);

        participation.VotingCompleted = true;
        participation.CompletedAt = DateTime.UtcNow;
        participation.SummarySent = emailSent;
        await _electionParticipationRepository.UpdateAsync(participation.Id, participation);

        await _unitOfWork.SaveChangesAsync();

        return Result.Success();
    }
}
