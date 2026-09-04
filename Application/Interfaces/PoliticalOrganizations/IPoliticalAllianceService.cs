using Application.Dtos.PoliticalAlliance;
using Application.Dtos.PoliticalParty;

namespace Application.Interfaces.PoliticalOrganizations;
public interface IPoliticalAllianceService
{
    Task<IReadOnlyList<PoliticalAllianceDto>> GetListAlliancesForPartyAsync(int partyId);
    Task<IReadOnlyList<PoliticalPartyDto>> GetAvailablePartiesForRequestAsync(int partyId);
    Task<Result<PoliticalAllianceDto>> SendAllianceRequestAsync(int requestingPartyId, int receivingPartyId);
    Task<Result> AcceptAllianceRequestAsync(int allianceId, int receivingPartyId);
    Task<Result> RejectAllianceRequestAsync(int allianceId, int receivingPartyId);
    Task<Result> CancelAllianceRequestAsync(int allianceId, int requestingPartyId);
    Task<Result> CanRequestAllianceAsync(int partyId);
    Task<Result> TerminateAllianceAsync(int allianceId, int partyId);
}
