using Application.Dtos.Candidate;
using Application.Interfaces;
using Application.ViewModels.Candidate;
using Domain.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System;
using System.IO;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;

namespace Web.Controllers;

[Authorize(Roles = "Leader")]
public class CandidatesController : Controller
{
    private readonly ICandidateService _candidateService;
    private readonly IUserRepository _userRepository;
    private readonly IWebHostEnvironment _webHostEnvironment;

    public CandidatesController(
        ICandidateService candidateService,
        IUserRepository userRepository,
        IWebHostEnvironment webHostEnvironment)
    {
        _candidateService = candidateService;
        _userRepository = userRepository;
        _webHostEnvironment = webHostEnvironment;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var partyId = await GetLeaderPartyIdAsync();
        if (!partyId.HasValue)
        {
            TempData["ErrorMessage"] = "Usted no tiene un partido político asignado. Por favor, póngase en contacto con el administrador.";
            return RedirectToAction("Index", "Leaders");
        }

        var dtos = await _candidateService.GetCandidatesByPartyAsync(partyId.Value);
        var viewModels = dtos.Select(d => new CandidateViewModel
        {
            Id = d.Id,
            PoliticalPartyId = d.PoliticalPartyId,
            FirstName = d.FirstName,
            LastName = d.LastName,
            PhotoUrl = d.PhotoUrl,
            IsActive = d.IsActive,
            CreatedAt = d.CreatedAt,
            UpdatedAt = d.UpdatedAt
        }).ToList();

        return View(viewModels);
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var partyId = await GetLeaderPartyIdAsync();
        if (!partyId.HasValue)
        {
            TempData["ErrorMessage"] = "Usted no tiene un partido político asignado. Por favor, póngase en contacto con el administrador.";
            return RedirectToAction("Index", "Leaders");
        }

        return View(new CreateCandidateViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateCandidateViewModel model)
    {
        var partyId = await GetLeaderPartyIdAsync();
        if (!partyId.HasValue)
        {
            TempData["ErrorMessage"] = "Usted no tiene un partido político asignado. Por favor, póngase en contacto con el administrador.";
            return RedirectToAction("Index", "Leaders");
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        string? photoUrl = null;
        if (model.Photo != null && model.Photo.Length > 0)
        {
            photoUrl = await UploadPhotoAsync(model.Photo);
        }

        var dto = new CreateCandidateDto
        {
            FirstName = model.FirstName,
            LastName = model.LastName,
            PhotoUrl = photoUrl
        };

        var result = await _candidateService.CreateCandidateAsync(dto, partyId.Value);
        if (result.IsFailure)
        {
            if (!string.IsNullOrEmpty(photoUrl))
            {
                DeletePhotoFile(photoUrl);
            }
            ModelState.AddModelError(string.Empty, result.Error);
            return View(model);
        }

        TempData["SuccessMessage"] = "Candidato registrado correctamente.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var partyId = await GetLeaderPartyIdAsync();
        if (!partyId.HasValue)
        {
            TempData["ErrorMessage"] = "Usted no tiene un partido político asignado. Por favor, póngase en contacto con el administrador.";
            return RedirectToAction("Index", "Leaders");
        }

        var result = await _candidateService.GetCandidateByIdAsync(id, partyId.Value);
        if (result.IsFailure)
        {
            return NotFound(result.Error);
        }

        var dto = result.Value;
        var model = new EditCandidateViewModel
        {
            Id = dto.Id,
            FirstName = dto.FirstName,
            LastName = dto.LastName,
            PhotoUrl = dto.PhotoUrl,
            IsActive = dto.IsActive
        };

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, EditCandidateViewModel model)
    {
        var partyId = await GetLeaderPartyIdAsync();
        if (!partyId.HasValue)
        {
            TempData["ErrorMessage"] = "Usted no tiene un partido político asignado. Por favor, póngase en contacto con el administrador.";
            return RedirectToAction("Index", "Leaders");
        }

        if (id != model.Id)
        {
            return BadRequest();
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        string? photoUrl = model.PhotoUrl;
        string? oldPhotoUrl = model.PhotoUrl;
        bool newPhotoUploaded = false;

        if (model.Photo != null && model.Photo.Length > 0)
        {
            photoUrl = await UploadPhotoAsync(model.Photo);
            newPhotoUploaded = true;
        }

        var dto = new UpdateCandidateDto
        {
            Id = model.Id,
            FirstName = model.FirstName,
            LastName = model.LastName,
            PhotoUrl = photoUrl,
            IsActive = model.IsActive
        };

        var result = await _candidateService.UpdateCandidateAsync(id, dto, partyId.Value);
        if (result.IsFailure)
        {
            if (newPhotoUploaded && !string.IsNullOrEmpty(photoUrl))
            {
                DeletePhotoFile(photoUrl);
            }
            ModelState.AddModelError(string.Empty, result.Error);
            return View(model);
        }

        if (newPhotoUploaded && !string.IsNullOrEmpty(oldPhotoUrl))
        {
            DeletePhotoFile(oldPhotoUrl);
        }

        TempData["SuccessMessage"] = "Candidato actualizado correctamente.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var partyId = await GetLeaderPartyIdAsync();
        if (!partyId.HasValue)
        {
            TempData["ErrorMessage"] = "Usted no tiene un partido político asignado. Por favor, póngase en contacto con el administrador.";
            return RedirectToAction("Index", "Leaders");
        }

        var result = await _candidateService.DeleteLogicalAsync(id, partyId.Value);
        if (result.IsFailure)
        {
            TempData["ErrorMessage"] = result.Error;
        }
        else
        {
            TempData["SuccessMessage"] = "Candidato desactivado correctamente.";
        }

        return RedirectToAction(nameof(Index));
    }

    private async Task<int?> GetLeaderPartyIdAsync()
    {
        var claim = User.FindFirst(ClaimTypes.NameIdentifier);
        if (claim == null || !int.TryParse(claim.Value, out var userId))
        {
            return null;
        }
        var user = await _userRepository.GetByIdAsync(userId);
        return user?.PoliticalPartyId;
    }

    private async Task<string?> UploadPhotoAsync(IFormFile file)
    {
        var uploadsFolder = Path.Combine(_webHostEnvironment.WebRootPath, "uploads", "candidatos");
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

        return $"/uploads/candidatos/{uniqueFileName}";
    }

    private void DeletePhotoFile(string photoUrl)
    {
        try
        {
            var relativePath = photoUrl.TrimStart('/');
            var physicalPath = Path.Combine(_webHostEnvironment.WebRootPath, relativePath.Replace('/', Path.DirectorySeparatorChar));
            if (System.IO.File.Exists(physicalPath))
            {
                System.IO.File.Delete(physicalPath);
            }
        }
        catch
        {
            // Suppress error
        }
    }
}
