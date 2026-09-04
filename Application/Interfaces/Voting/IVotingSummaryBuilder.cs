using Domain.Entities;

namespace Application.Interfaces.Voting;


public interface IVotingSummaryBuilder
{
    string BuildSummary(Election election, List<ElectiveOffice> activeOffices, List<Vote> ballotVotes, Dictionary<int, Candidate> candidates, Dictionary<int, PoliticalParty> parties);
}
