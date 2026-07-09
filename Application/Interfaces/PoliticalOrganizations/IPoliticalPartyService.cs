using Application.Dtos.PoliticalParty;

namespace Application.Interfaces.PoliticalOrganizations;

public interface IPoliticalPartyService
{
    Task<IReadOnlyList<PoliticalPartyDto>> GetAllPartiesAsync();
    Task<Result<PoliticalPartyDto>> GetPartyByIdAsync(int id);
    Task<Result<PoliticalPartyDto>> CreatePartyAsync(CreatePoliticalPartyDto dto);
    Task<Result<PoliticalPartyDto>> UpdatePartyAsync(int id, UpdatePoliticalPartyDto dto);
    Task<Result> DeleteLogicalAsync(int id);
}
