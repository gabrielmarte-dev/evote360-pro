using Application.Dtos.ElectiveOffice;

namespace Application.Interfaces.Elections;

public interface IElectiveOfficeService
{
    Task<IReadOnlyList<ElectiveOfficeDto>> GetAllOfficesAsync();
    Task<Result<ElectiveOfficeDto>> GetOfficeByIdAsync(int id);
    Task<Result<ElectiveOfficeDto>> CreateOfficeAsync(CreateElectiveOfficeDto dto);
    Task<Result<ElectiveOfficeDto>> UpdateOfficeAsync(int id, UpdateElectiveOfficeDto dto);
    Task<Result> DeleteLogicalAsync(int id);
}
