using Application.Dtos.Citizen;
using Application.Interfaces.CitizenRegistry;
using Application.ViewModels.Citizen;
using Domain.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Web.Controllers;

[Authorize(Roles = "Admin")]
public class CitizensController : Controller
{
    private readonly ICitizenService _citizenService;
    private readonly IElectionRepository _electionRepository;

    public CitizensController(ICitizenService citizenService, IElectionRepository electionRepository)
    {
        _citizenService = citizenService;
        _electionRepository = electionRepository;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var dtos = await _citizenService.GetAllCitizensAsync();
        var viewModels = dtos.Select(c => new CitizenViewModel
        {
            Id = c.Id,
            FirstName = c.FirstName,
            LastName = c.LastName,
            Email = c.Email,
            IdentityDocumentNumber = c.IdentityDocumentNumber,
            IsActive = c.IsActive,
            CreatedAt = c.CreatedAt,
            UpdatedAt = c.UpdatedAt
        }).ToList();

        var activeElection = await _electionRepository.GetActiveElectionAsync();
        ViewBag.IsElectionActive = activeElection != null;

        return View(viewModels);
    }

    [HttpGet]
    public IActionResult Create()
    {
        return View(new CreateCitizenViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateCitizenViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var dto = new CreateCitizenDto
        {
            FirstName = model.FirstName,
            LastName = model.LastName,
            Email = model.Email,
            IdentityDocumentNumber = model.IdentityDocumentNumber
        };

        var result = await _citizenService.CreateCitizenAsync(dto);
        if (result.IsFailure)
        {
            ModelState.AddModelError(string.Empty, result.Error);
            return View(model);
        }

        TempData["SuccessMessage"] = "Ciudadano creado correctamente.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var result = await _citizenService.GetCitizenByIdAsync(id);
        if (result.IsFailure)
        {
            return NotFound(result.Error);
        }

        var dto = result.Value;
        var model = new EditCitizenViewModel
        {
            Id = dto.Id,
            FirstName = dto.FirstName,
            LastName = dto.LastName,
            Email = dto.Email,
            IdentityDocumentNumber = dto.IdentityDocumentNumber,
            IsActive = dto.IsActive
        };

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, EditCitizenViewModel model)
    {
        if (id != model.Id)
        {
            return BadRequest();
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var dto = new UpdateCitizenDto
        {
            Id = model.Id,
            FirstName = model.FirstName,
            LastName = model.LastName,
            Email = model.Email,
            IdentityDocumentNumber = model.IdentityDocumentNumber,
            IsActive = model.IsActive
        };

        var result = await _citizenService.UpdateCitizenAsync(id, dto);
        if (result.IsFailure)
        {
            ModelState.AddModelError(string.Empty, result.Error);
            return View(model);
        }

        TempData["SuccessMessage"] = "Ciudadano actualizado correctamente.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await _citizenService.DeleteLogicalAsync(id);
        if (result.IsFailure)
        {
            TempData["ErrorMessage"] = result.Error;
        }
        else
        {
            TempData["SuccessMessage"] = "Ciudadano desactivado correctamente.";
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Activate(int id)
    {
        var citizenResult = await _citizenService.GetCitizenByIdAsync(id);
        if (citizenResult.IsFailure)
        {
            TempData["ErrorMessage"] = citizenResult.Error;
            return RedirectToAction(nameof(Index));
        }

        var dto = new UpdateCitizenDto
        {
            FirstName = citizenResult.Value.FirstName,
            LastName = citizenResult.Value.LastName,
            Email = citizenResult.Value.Email,
            IdentityDocumentNumber = citizenResult.Value.IdentityDocumentNumber,
            IsActive = true
        };

        var result = await _citizenService.UpdateCitizenAsync(id, dto);
        if (result.IsFailure)
        {
            TempData["ErrorMessage"] = result.Error;
        }
        else
        {
            TempData["SuccessMessage"] = "Ciudadano activado correctamente.";
        }

        return RedirectToAction(nameof(Index));
    }
}
