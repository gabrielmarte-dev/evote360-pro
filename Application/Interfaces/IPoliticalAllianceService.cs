using Application.Dtos.PoliticalAlliance;
using Application.Dtos.PoliticalParty;
using Domain.Enums;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Application.Interfaces;

public interface IPoliticalAllianceService
{
    Task<IReadOnlyList<PoliticalAllianceDto>> GetListAlliancesForPartyAsync(int partyId);
    Task<IReadOnlyList<PoliticalPartyDto>> GetAvailablePartiesForRequestAsync(int partyId);
    Task<Result<PoliticalAllianceDto>> SendAllianceRequestAsync(int requestingPartyId, int receivingPartyId);
    Task<Result> AcceptAllianceRequestAsync(int allianceId, int receivingPartyId);
    Task<Result> RejectAllianceRequestAsync(int allianceId, int receivingPartyId);
    Task<Result> CancelAllianceRequestAsync(int allianceId, int requestingPartyId);
}
