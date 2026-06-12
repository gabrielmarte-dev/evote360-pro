using Application.Dtos.PoliticalAlliance;
using Application.Interfaces;
using Application.ViewModels.PoliticalAlliance;
using Application.ViewModels.PoliticalParty;
using Domain.Enums;
using Domain.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;

namespace Web.Controllers;

[Authorize(Roles = "Leader")]
public class PoliticalAlliancesController : Controller
{
    private readonly IPoliticalAllianceService _politicalAllianceService;
    private readonly IUserRepository _userRepository;

    public PoliticalAlliancesController(
        IPoliticalAllianceService politicalAllianceService,
        IUserRepository userRepository)
    {
        _politicalAllianceService = politicalAllianceService;
        _userRepository = userRepository;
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

        var dtos = await _politicalAllianceService.GetListAlliancesForPartyAsync(partyId.Value);
        var viewModels = dtos.Select(d => new PoliticalAllianceViewModel
        {
            Id = d.Id,
            RequestingPartyId = d.RequestingPartyId,
            RequestingPartyName = d.RequestingPartyName,
            RequestingPartyAcronym = d.RequestingPartyAcronym,
            RequestingPartyLogoUrl = d.RequestingPartyLogoUrl,
            ReceivingPartyId = d.ReceivingPartyId,
            ReceivingPartyName = d.ReceivingPartyName,
            ReceivingPartyAcronym = d.ReceivingPartyAcronym,
            ReceivingPartyLogoUrl = d.ReceivingPartyLogoUrl,
            Status = d.Status,
            StatusDescription = d.StatusDescription,
            RequestedAt = d.RequestedAt,
            RespondedAt = d.RespondedAt,
            IsActive = d.IsActive
        }).ToList();

        // Guardamos el partyId del dirigente en el ViewBag para filtrar en la vista
        ViewBag.LeaderPartyId = partyId.Value;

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

        // Validar si el partido ya cuenta con una alianza activa antes de permitir crear una
        var alliances = await _politicalAllianceService.GetListAlliancesForPartyAsync(partyId.Value);
        if (alliances.Any(a => a.IsActive && a.Status == AllianceStatus.Accepted))
        {
            TempData["ErrorMessage"] = "Su partido político ya cuenta con una alianza activa vigente.";
            return RedirectToAction(nameof(Index));
        }

        var availablePartiesDtos = await _politicalAllianceService.GetAvailablePartiesForRequestAsync(partyId.Value);
        var availableParties = availablePartiesDtos.Select(p => new PoliticalPartyViewModel
        {
            Id = p.Id,
            Name = p.Name,
            Acronym = p.Acronym,
            Description = p.Description,
            LogoUrl = p.LogoUrl,
            IsActive = p.IsActive,
            CreatedAt = p.CreatedAt,
            UpdatedAt = p.UpdatedAt
        }).ToList();

        var model = new SendAllianceRequestViewModel
        {
            AvailableParties = availableParties
        };

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(SendAllianceRequestViewModel model)
    {
        var partyId = await GetLeaderPartyIdAsync();
        if (!partyId.HasValue)
        {
            TempData["ErrorMessage"] = "Usted no tiene un partido político asignado. Por favor, póngase en contacto con el administrador.";
            return RedirectToAction("Index", "Leaders");
        }

        if (!ModelState.IsValid)
        {
            var availablePartiesDtos = await _politicalAllianceService.GetAvailablePartiesForRequestAsync(partyId.Value);
            model.AvailableParties = availablePartiesDtos.Select(p => new PoliticalPartyViewModel
            {
                Id = p.Id,
                Name = p.Name,
                Acronym = p.Acronym,
                Description = p.Description,
                LogoUrl = p.LogoUrl,
                IsActive = p.IsActive,
                CreatedAt = p.CreatedAt,
                UpdatedAt = p.UpdatedAt
            }).ToList();

            return View(model);
        }

        var result = await _politicalAllianceService.SendAllianceRequestAsync(partyId.Value, model.ReceivingPartyId);
        if (result.IsFailure)
        {
            ModelState.AddModelError(string.Empty, result.Error);
            
            var availablePartiesDtos = await _politicalAllianceService.GetAvailablePartiesForRequestAsync(partyId.Value);
            model.AvailableParties = availablePartiesDtos.Select(p => new PoliticalPartyViewModel
            {
                Id = p.Id,
                Name = p.Name,
                Acronym = p.Acronym,
                Description = p.Description,
                LogoUrl = p.LogoUrl,
                IsActive = p.IsActive,
                CreatedAt = p.CreatedAt,
                UpdatedAt = p.UpdatedAt
            }).ToList();

            return View(model);
        }

        TempData["SuccessMessage"] = "Solicitud de alianza enviada correctamente.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Accept(int id)
    {
        var partyId = await GetLeaderPartyIdAsync();
        if (!partyId.HasValue)
        {
            TempData["ErrorMessage"] = "Usted no tiene un partido político asignado. Por favor, póngase en contacto con el administrador.";
            return RedirectToAction("Index", "Leaders");
        }

        var result = await _politicalAllianceService.AcceptAllianceRequestAsync(id, partyId.Value);
        if (result.IsFailure)
        {
            TempData["ErrorMessage"] = result.Error;
        }
        else
        {
            TempData["SuccessMessage"] = "Solicitud de alianza aceptada correctamente.";
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reject(int id)
    {
        var partyId = await GetLeaderPartyIdAsync();
        if (!partyId.HasValue)
        {
            TempData["ErrorMessage"] = "Usted no tiene un partido político asignado. Por favor, póngase en contacto con el administrador.";
            return RedirectToAction("Index", "Leaders");
        }

        var result = await _politicalAllianceService.RejectAllianceRequestAsync(id, partyId.Value);
        if (result.IsFailure)
        {
            TempData["ErrorMessage"] = result.Error;
        }
        else
        {
            TempData["SuccessMessage"] = "Solicitud de alianza rechazada correctamente.";
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id)
    {
        var partyId = await GetLeaderPartyIdAsync();
        if (!partyId.HasValue)
        {
            TempData["ErrorMessage"] = "Usted no tiene un partido político asignado. Por favor, póngase en contacto con el administrador.";
            return RedirectToAction("Index", "Leaders");
        }

        var result = await _politicalAllianceService.CancelAllianceRequestAsync(id, partyId.Value);
        if (result.IsFailure)
        {
            TempData["ErrorMessage"] = result.Error;
        }
        else
        {
            TempData["SuccessMessage"] = "Solicitud de alianza cancelada correctamente.";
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
}
