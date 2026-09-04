using Application.Dtos.Candidate;
using Application.ViewModels.Candidate;
using Application.Common.Mappings;
using Domain.Interfaces;
using Web.Filters;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Application.Interfaces.Candidacies;
using Application.Interfaces.Storage;
using Application.Interfaces.IdentityAndAccess;

namespace Web.Controllers;

[Authorize(Roles = "Leader")]
[RequireAssignedParty]
public class CandidatesController : Controller
{
    private readonly ICandidateService _candidateService;
    private readonly ICurrentUserService _currentUserService;
    private readonly IFileStorageService _fileStorageService;
    private readonly IElectionRepository _electionRepository;
    private readonly ILogger<CandidatesController> _logger;

    public CandidatesController(
        ICandidateService candidateService,
        ICurrentUserService currentUserService,
        IFileStorageService fileStorageService,
        IElectionRepository electionRepository,
        ILogger<CandidatesController> logger)
    {
        _candidateService = candidateService;
        _currentUserService = currentUserService;
        _fileStorageService = fileStorageService;
        _electionRepository = electionRepository;
        _logger = logger;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var partyId = (await _currentUserService.GetPoliticalPartyIdAsync())!.Value;
        var dtos = await _candidateService.GetCandidatesByPartyAsync(partyId);
        var viewModels = dtos.Select(d => d.ToViewModel()).ToList();

        var activeElection = await _electionRepository.GetActiveElectionAsync();
        ViewBag.IsElectionActive = activeElection != null;

        return View(viewModels);
    }

    [HttpGet]
    public IActionResult Create()
    {
        return View(new CreateCandidateViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateCandidateViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var partyId = (await _currentUserService.GetPoliticalPartyIdAsync())!.Value;
        string? photoUrl = null;

        if (model.Photo != null && model.Photo.Length > 0)
        {
            var extension = System.IO.Path.GetExtension(model.Photo.FileName).ToLower();
            if (extension != ".jpg" && extension != ".jpeg" && extension != ".png")
            {
                ModelState.AddModelError("Photo", "La foto del candidato debe ser una imagen válida.");
                return View(model);
            }

            try
            {
                photoUrl = await _fileStorageService.SaveFileAsync(model.Photo, "candidatos");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al subir la foto del candidato");
                ModelState.AddModelError(string.Empty, "Ocurrió un error al subir la foto del candidato.");
                return View(model);
            }
        }

        var dto = new CreateCandidateDto
        {
            FirstName = model.FirstName,
            LastName = model.LastName,
            PhotoUrl = photoUrl
        };

        var result = await _candidateService.CreateCandidateAsync(dto, partyId);
        if (result.IsFailure)
        {
            if (!string.IsNullOrEmpty(photoUrl))
            {
                _fileStorageService.DeleteFile(photoUrl);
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
        var partyId = (await _currentUserService.GetPoliticalPartyIdAsync())!.Value;
        var result = await _candidateService.GetCandidateByIdAsync(id, partyId);
        if (result.IsFailure)
        {
            return NotFound(result.Error);
        }

        var model = result.Value.ToEditViewModel();
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, EditCandidateViewModel model)
    {
        if (id != model.Id)
        {
            return BadRequest();
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var partyId = (await _currentUserService.GetPoliticalPartyIdAsync())!.Value;
        string? photoUrl = model.PhotoUrl;
        string? oldPhotoUrl = model.PhotoUrl;
        bool newPhotoUploaded = false;

        if (model.Photo != null && model.Photo.Length > 0)
        {
            var extension = System.IO.Path.GetExtension(model.Photo.FileName).ToLower();
            if (extension != ".jpg" && extension != ".jpeg" && extension != ".png")
            {
                ModelState.AddModelError("Photo", "La foto del candidato debe ser una imagen válida.");
                return View(model);
            }

            try
            {
                photoUrl = await _fileStorageService.SaveFileAsync(model.Photo, "candidatos");
                newPhotoUploaded = true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al subir la foto editada del candidato");
                ModelState.AddModelError(string.Empty, "Ocurrió un error al subir la foto del candidato.");
                return View(model);
            }
        }

        var dto = new UpdateCandidateDto
        {
            Id = model.Id,
            FirstName = model.FirstName,
            LastName = model.LastName,
            PhotoUrl = photoUrl,
            IsActive = model.IsActive
        };

        var result = await _candidateService.UpdateCandidateAsync(id, dto, partyId);
        if (result.IsFailure)
        {
            if (newPhotoUploaded && !string.IsNullOrEmpty(photoUrl))
            {
                _fileStorageService.DeleteFile(photoUrl);
            }
            ModelState.AddModelError(string.Empty, result.Error);
            return View(model);
        }

        if (newPhotoUploaded && !string.IsNullOrEmpty(oldPhotoUrl))
        {
            _fileStorageService.DeleteFile(oldPhotoUrl);
        }

        TempData["SuccessMessage"] = "Candidato actualizado correctamente.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var partyId = (await _currentUserService.GetPoliticalPartyIdAsync())!.Value;
        var result = await _candidateService.DeleteLogicalAsync(id, partyId);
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
}
