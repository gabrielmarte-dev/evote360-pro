using Application.Dtos.PoliticalParty;
using Application.Interfaces;
using Application.ViewModels.PoliticalParty;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Web.Controllers;

[Authorize(Roles = "Admin")]
public class PoliticalPartiesController : Controller
{
    private readonly IPoliticalPartyService _politicalPartyService;
    private readonly IWebHostEnvironment _webHostEnvironment;

    public PoliticalPartiesController(
        IPoliticalPartyService politicalPartyService,
        IWebHostEnvironment webHostEnvironment)
    {
        _politicalPartyService = politicalPartyService;
        _webHostEnvironment = webHostEnvironment;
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
            logoUrl = await UploadLogoAsync(model.Logo);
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
                DeleteLogoFile(logoUrl);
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
            logoUrl = await UploadLogoAsync(model.Logo);
            newLogoUploaded = true;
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
                DeleteLogoFile(logoUrl);
            }
            ModelState.AddModelError(string.Empty, result.Error);
            return View(model);
        }

        if (newLogoUploaded && !string.IsNullOrEmpty(oldLogoUrl))
        {
            DeleteLogoFile(oldLogoUrl);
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

    private async Task<string?> UploadLogoAsync(IFormFile file)
    {
        var uploadsFolder = Path.Combine(_webHostEnvironment.WebRootPath, "uploads", "logos");
        if (!Directory.Exists(uploadsFolder))
        {
            Directory.CreateDirectory(uploadsFolder);
        }

        var uniqueFileName = $"{Guid.NewGuid()}_{Path.GetFileName(file.FileName)}";
        var filePath = Path.Combine(uploadsFolder, uniqueFileName);

        using (var fileStream = new FileStream(filePath, FileMode.Create))
        {
            await file.CopyToAsync(fileStream);
        }

        return $"/uploads/logos/{uniqueFileName}";
    }

    private void DeleteLogoFile(string logoUrl)
    {
        try
        {
            var relativePath = logoUrl.TrimStart('/');
            var physicalPath = Path.Combine(_webHostEnvironment.WebRootPath, relativePath.Replace('/', Path.DirectorySeparatorChar));
            if (System.IO.File.Exists(physicalPath))
            {
                System.IO.File.Delete(physicalPath);
            }
        }
        catch
        {
            // Ignore error to avoid blocking the workflow
        }
    }
}
