namespace Application.Interfaces.Voting;

public interface IVotingFinalizationService
{
    Task<Result> FinalizeVotingAsync(int citizenId, string ballotId);
}
