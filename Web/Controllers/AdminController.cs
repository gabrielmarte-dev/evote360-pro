using Application.Interfaces.Administration;
using Application.ViewModels.Elecciones;
using Application.ViewModels.Home;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Web.Controllers;

[Authorize(Roles = "Admin")]
public class AdminController : Controller
{
    private readonly IAdminService _adminService;

    public AdminController(IAdminService adminService)
    {
        _adminService = adminService;
    }

    [HttpGet]
    public async Task<IActionResult> Index(int? year)
    {
        var totalCitizens = await _adminService.GetTotalCitizensAsync();

        var totalActiveParties =
            await _adminService.GetTotalActivePartiesAsync();

        var activeElection =
            await _adminService.GetActiveElectionAsync();

        var historicalYears =
            await _adminService.GetHistoricalElectionYearsAsync();

        var historicalElections = new List<ElectionViewModel>();
        int? selectedYear = null;

        bool isFilterRequested = Request.Query.ContainsKey("year");

        if (isFilterRequested)
        {
            if (!year.HasValue)
            {
                ViewBag.ErrorMessage = "Debe seleccionar un año para consultar el resumen electoral.";
            }
            else
            {
                selectedYear = year.Value;

                historicalElections =
                    await _adminService.GetHistoricalElectionsByYearAsync(selectedYear.Value);

                if (!historicalElections.Any())
                {
                    ViewBag.ErrorMessage = "No existen elecciones registradas para el año seleccionado.";
                }
            }
        }
        else
        {
            if (historicalYears.Any())
            {
                selectedYear = historicalYears.Max();

                historicalElections =
                    await _adminService.GetHistoricalElectionsByYearAsync(selectedYear.Value);
            }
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