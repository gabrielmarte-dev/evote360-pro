using Application.Dtos.Citizen;

namespace Application.Interfaces.CitizenRegistry;

public interface ICitizenService
{
    Task<IReadOnlyList<CitizenDto>> GetAllCitizensAsync();
    Task<Result<CitizenDto>> GetCitizenByIdAsync(int id);
    Task<Result<CitizenDto>> CreateCitizenAsync(CreateCitizenDto dto);
    Task<Result<CitizenDto>> UpdateCitizenAsync(int id, UpdateCitizenDto dto);
    Task<Result> DeleteLogicalAsync(int id);
}
