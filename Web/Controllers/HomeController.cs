using Application.Interfaces;
using Application.ViewModels.Home;
using Application.ViewModels.Elecciones;
using Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Web.Controllers;

[Authorize(Roles = "Admin")]
public class HomeController : Controller
{
    private readonly ICitizenService _citizenService;
    private readonly IPoliticalPartyService _politicalPartyService;
    private readonly IElectionService _electionService;

    public HomeController(
        ICitizenService citizenService,
        IPoliticalPartyService politicalPartyService,
        IElectionService electionService)
    {
        _citizenService = citizenService;
        _politicalPartyService = politicalPartyService;
        _electionService = electionService;
    }

    [HttpGet]
    public async Task<IActionResult> Index(int? year)
    {
        // 1. Total ciudadanos registrados
        var citizens = await _citizenService.GetAllCitizensAsync();
        int totalCitizens = citizens.Count;

        // 2. Total partidos activos
        var parties = await _politicalPartyService.GetAllPartiesAsync();
        int totalActiveParties = parties.Count(p => p.IsActive);

        // 3. Elección activa e históricas
        var elections = await _electionService.GetAllElectionsAsync();
        
        var activeElectionDto = elections.FirstOrDefault(e => e.Status == ElectionStatus.Active);
        ElectionViewModel? activeElection = null;
        if (activeElectionDto != null)
        {
            activeElection = new ElectionViewModel
            {
                Id = activeElectionDto.Id,
                Name = activeElectionDto.Name,
                ElectionDate = activeElectionDto.ElectionDate,
                Status = activeElectionDto.Status,
                Description = activeElectionDto.Description,
                CreatedAt = activeElectionDto.CreatedAt,
                ActivatedAt = activeElectionDto.ActivatedAt,
                FinalizedAt = activeElectionDto.FinalizedAt
            };
        }

        // Obtener elecciones finalizadas e indexar sus años
        var finishedElections = elections.Where(e => e.Status == ElectionStatus.Finished).ToList();
        var historicalYears = finishedElections
            .Where(e => e.FinalizedAt.HasValue)
            .Select(e => e.FinalizedAt!.Value.Year)
            .Distinct()
            .OrderByDescending(y => y)
            .ToList();

        // Determinar año seleccionado
        int? selectedYear = year;
        if (!selectedYear.HasValue && historicalYears.Any())
        {
            selectedYear = historicalYears.First();
        }

        // Filtrar elecciones pasadas por el año seleccionado
        var historicalElections = new List<ElectionViewModel>();
        if (selectedYear.HasValue)
        {
            historicalElections = finishedElections
                .Where(e => e.FinalizedAt.HasValue && e.FinalizedAt!.Value.Year == selectedYear.Value)
                .Select(e => new ElectionViewModel
                {
                    Id = e.Id,
                    Name = e.Name,
                    ElectionDate = e.ElectionDate,
                    Status = e.Status,
                    Description = e.Description,
                    CreatedAt = e.CreatedAt,
                    ActivatedAt = e.ActivatedAt,
                    FinalizedAt = e.FinalizedAt
                })
                .ToList();
        }

        var viewModel = new AdminDashboardViewModel
        {
            TotalCitizens = totalCitizens,
            TotalActiveParties = totalActiveParties,
            ActiveElection = activeElection,
            HistoricalYears = historicalYears,
            SelectedYear = selectedYear,
            HistoricalElections = historicalElections
        };

        return View(viewModel);
    }
}
