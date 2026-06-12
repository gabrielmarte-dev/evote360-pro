using Application.Common;
using Application.Dtos.Election;
using Application.ViewModels.Elecciones;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Application.Interfaces;

public interface IElectionService
{
    Task<IReadOnlyList<ElectionDto>> GetAllElectionsAsync();
    Task<Result<ElectionDto>> CreateElectionAsync(CreateElectionDto dto);
    Task<Result> ActivateElectionAsync(int id);
    Task<Result> FinalizeElectionAsync(int id);
    Task<Result<ElectionResultViewModel>> GetElectionResultsAsync(int id);
}
