using Application.Dtos.Election;
using Application.Interfaces.Elections;
using Application.ViewModels.Elecciones;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Web.Controllers;

[Authorize(Roles = "Admin")]
public class EleccionesController : Controller
{
    private readonly IElectionService _electionService;

    public EleccionesController(IElectionService electionService)
    {
        _electionService = electionService;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var dtos = await _electionService.GetAllElectionsAsync();
        var viewModels = dtos.Select(d => new ElectionViewModel
        {
            Id = d.Id,
            Name = d.Name,
            ElectionDate = d.ElectionDate,
            Status = d.Status,
            Description = d.Description,
            CreatedAt = d.CreatedAt,
            ActivatedAt = d.ActivatedAt,
            FinalizedAt = d.FinalizedAt
        }).ToList();

        return View(viewModels);
    }

    [HttpGet]
    public IActionResult Create()
    {
        return View(new CreateElectionViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateElectionViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var dto = new CreateElectionDto
        {
            Name = model.Name,
            ElectionDate = model.ElectionDate,
            Description = model.Description
        };

        var result = await _electionService.CreateElectionAsync(dto);
        if (result.IsFailure)
        {
            ModelState.AddModelError(string.Empty, result.Error);
            return View(model);
        }

        TempData["SuccessMessage"] = "Elección creada correctamente.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Activate(int id)
    {
        var result = await _electionService.ActivateElectionAsync(id);
        if (result.IsFailure)
        {
            TempData["ErrorMessage"] = result.Error;
        }
        else
        {
            TempData["SuccessMessage"] = "Elección activada correctamente e inicio del proceso electoral.";
        }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Finalize(int id)
    {
        var result = await _electionService.FinalizeElectionAsync(id);
        if (result.IsFailure)
        {
            TempData["ErrorMessage"] = result.Error;
        }
        else
        {
            TempData["SuccessMessage"] = "Elección finalizada correctamente. El proceso de votación ha sido cerrado.";
        }
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Results(int id)
    {
        var result = await _electionService.GetElectionResultsAsync(id);
        if (result.IsFailure)
        {
            TempData["ErrorMessage"] = result.Error;
            return RedirectToAction(nameof(Index));
        }

        return View(result.Value);
    }
}
