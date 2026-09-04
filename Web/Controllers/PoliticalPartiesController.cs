using Application.Dtos.PoliticalParty;
using Application.Interfaces.PoliticalOrganizations;
using Application.Interfaces.Storage;
using Application.ViewModels.PoliticalParty;
using Domain.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Web.Controllers;

[Authorize(Roles = "Admin")]
public class PoliticalPartiesController : Controller
{
    private readonly IPoliticalPartyService _politicalPartyService;
    private readonly IFileStorageService _fileStorageService;
    private readonly IElectionRepository _electionRepository;

    public PoliticalPartiesController(
        IPoliticalPartyService politicalPartyService,
        IFileStorageService fileStorageService,
        IElectionRepository electionRepository)
    {
        _politicalPartyService = politicalPartyService;
        _fileStorageService = fileStorageService;
        _electionRepository = electionRepository;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var dtos = await _politicalPartyService.GetAllPartiesAsync();
        var viewModels = dtos.Select(d => new PoliticalPartyViewModel
        {
            Id = d.Id,
            Name = d.Name,
            Description = d.Description,
            Acronym = d.Acronym,
            LogoUrl = d.LogoUrl,
            IsActive = d.IsActive,
            CreatedAt = d.CreatedAt,
            UpdatedAt = d.UpdatedAt
        }).ToList();

        var activeElection = await _electionRepository.GetActiveElectionAsync();
        ViewBag.IsElectionActive = activeElection != null;

        return View(viewModels);
    }

    [HttpGet]
    public IActionResult Create()
    {
        return View(new CreatePoliticalPartyViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreatePoliticalPartyViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        string? logoUrl = null;
        if (model.Logo != null && model.Logo.Length > 0)
        {
            var extension = System.IO.Path.GetExtension(model.Logo.FileName).ToLower();
            if (extension != ".jpg" && extension != ".jpeg" && extension != ".png")
            {
                ModelState.AddModelError("Logo", "El logo del partido debe ser una imagen válida.");
                return View(model);
            }

            try
            {
                logoUrl = await _fileStorageService.SaveFileAsync(model.Logo, "logos");
            }
            catch (Exception)
            {
                ModelState.AddModelError(string.Empty, "Ocurrió un error al subir el logo.");
                return View(model);
            }
        }

        var dto = new CreatePoliticalPartyDto
        {
            Name = model.Name,
            Description = model.Description,
            Acronym = model.Acronym,
            LogoUrl = logoUrl
        };

        var result = await _politicalPartyService.CreatePartyAsync(dto);
        if (result.IsFailure)
        {
            if (!string.IsNullOrEmpty(logoUrl))
            {
                _fileStorageService.DeleteFile(logoUrl);
            }
            ModelState.AddModelError(string.Empty, result.Error);
            return View(model);
        }

        TempData["SuccessMessage"] = "Partido político creado correctamente.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var result = await _politicalPartyService.GetPartyByIdAsync(id);
        if (result.IsFailure)
        {
            return NotFound(result.Error);
        }

        var dto = result.Value;
        var model = new EditPoliticalPartyViewModel
        {
            Id = dto.Id,
            Name = dto.Name,
            Description = dto.Description,
            Acronym = dto.Acronym,
            LogoUrl = dto.LogoUrl,
            IsActive = dto.IsActive
        };

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, EditPoliticalPartyViewModel model)
    {
        if (id != model.Id)
        {
            return BadRequest();
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        string? logoUrl = model.LogoUrl;
        string? oldLogoUrl = model.LogoUrl;
        bool newLogoUploaded = false;

        if (model.Logo != null && model.Logo.Length > 0)
        {
            var extension = System.IO.Path.GetExtension(model.Logo.FileName).ToLower();
            if (extension != ".jpg" && extension != ".jpeg" && extension != ".png")
            {
                ModelState.AddModelError("Logo", "El logo del partido debe ser una imagen válida.");
                return View(model);
            }

            try
            {
                logoUrl = await _fileStorageService.SaveFileAsync(model.Logo, "logos");
                newLogoUploaded = true;
            }
            catch (Exception)
            {
                ModelState.AddModelError(string.Empty, "Ocurrió un error al subir el logo.");
                return View(model);
            }
        }

        var dto = new UpdatePoliticalPartyDto
        {
            Id = model.Id,
            Name = model.Name,
            Description = model.Description,
            Acronym = model.Acronym,
            LogoUrl = logoUrl,
            IsActive = model.IsActive
        };

        var result = await _politicalPartyService.UpdatePartyAsync(id, dto);
        if (result.IsFailure)
        {
            if (newLogoUploaded && !string.IsNullOrEmpty(logoUrl))
            {
                _fileStorageService.DeleteFile(logoUrl);
            }
            ModelState.AddModelError(string.Empty, result.Error);
            return View(model);
        }

        if (newLogoUploaded && !string.IsNullOrEmpty(oldLogoUrl))
        {
            _fileStorageService.DeleteFile(oldLogoUrl);
        }

        TempData["SuccessMessage"] = "Partido político actualizado correctamente.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await _politicalPartyService.DeleteLogicalAsync(id);
        if (result.IsFailure)
        {
            TempData["ErrorMessage"] = result.Error;
        }
        else
        {
            TempData["SuccessMessage"] = "Partido político desactivado correctamente.";
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Activate(int id)
    {
        var partyResult = await _politicalPartyService.GetPartyByIdAsync(id);
        if (partyResult.IsFailure)
        {
            TempData["ErrorMessage"] = partyResult.Error;
            return RedirectToAction(nameof(Index));
        }

        var dto = new UpdatePoliticalPartyDto
        {
            Id = partyResult.Value.Id,
            Name = partyResult.Value.Name,
            Description = partyResult.Value.Description,
            Acronym = partyResult.Value.Acronym,
            LogoUrl = partyResult.Value.LogoUrl,
            IsActive = true
        };

        var result = await _politicalPartyService.UpdatePartyAsync(id, dto);
        if (result.IsFailure)
        {
            TempData["ErrorMessage"] = result.Error;
        }
        else
        {
            TempData["SuccessMessage"] = "Partido político activado correctamente.";
        }

        return RedirectToAction(nameof(Index));
    }
}
