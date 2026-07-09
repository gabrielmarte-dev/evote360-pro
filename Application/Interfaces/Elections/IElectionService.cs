using Application.Dtos.Election;
using Application.ViewModels.Elecciones;

namespace Application.Interfaces.Elections;

public interface IElectionService
{
    Task<IReadOnlyList<ElectionDto>> GetAllElectionsAsync();
    Task<Result<ElectionDto>> CreateElectionAsync(CreateElectionDto dto);
    Task<Result> ActivateElectionAsync(int id);
    Task<Result> FinalizeElectionAsync(int id);
    Task<Result<ElectionResultViewModel>> GetElectionResultsAsync(int id);
}
