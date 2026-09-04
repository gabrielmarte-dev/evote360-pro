using Application.ViewModels.PoliticalAlliance;
using Application.Common.Mappings;
using Domain.Interfaces;
using Web.Filters;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Application.Interfaces.PoliticalOrganizations;
using Application.Interfaces.IdentityAndAccess;

namespace Web.Controllers;

[Authorize(Roles = "Leader")]
[RequireAssignedParty]
public class PoliticalAlliancesController : Controller
{
    private readonly IPoliticalAllianceService _politicalAllianceService;
    private readonly ICurrentUserService _currentUserService;
    private readonly IElectionRepository _electionRepository;

    public PoliticalAlliancesController(
        IPoliticalAllianceService politicalAllianceService,
        ICurrentUserService currentUserService,
        IElectionRepository electionRepository)
    {
        _politicalAllianceService = politicalAllianceService;
        _currentUserService = currentUserService;
        _electionRepository = electionRepository;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var partyId = (await _currentUserService.GetPoliticalPartyIdAsync())!.Value;
        var dtos = await _politicalAllianceService.GetListAlliancesForPartyAsync(partyId);
        var viewModels = dtos.Select(d => d.ToViewModel()).ToList();

        var indexViewModel = new PoliticalAllianceIndexViewModel
        {
            LeaderPartyId = partyId,
            Alliances = viewModels
        };

        var activeElection = await _electionRepository.GetActiveElectionAsync();
        ViewBag.IsElectionActive = activeElection != null;

        return View(indexViewModel);
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var partyId = (await _currentUserService.GetPoliticalPartyIdAsync())!.Value;

        var canRequestResult = await _politicalAllianceService.CanRequestAllianceAsync(partyId);
        if (canRequestResult.IsFailure)
        {
            TempData["ErrorMessage"] = canRequestResult.Error;
            return RedirectToAction(nameof(Index));
        }

        var availablePartiesDtos = await _politicalAllianceService.GetAvailablePartiesForRequestAsync(partyId);
        var availableParties = availablePartiesDtos.Select(p => p.ToViewModel()).ToList();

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
        var partyId = (await _currentUserService.GetPoliticalPartyIdAsync())!.Value;

        if (!ModelState.IsValid)
        {
            var availablePartiesDtos = await _politicalAllianceService.GetAvailablePartiesForRequestAsync(partyId);
            model.AvailableParties = availablePartiesDtos.Select(p => p.ToViewModel()).ToList();
            return View(model);
        }

        var result = await _politicalAllianceService.SendAllianceRequestAsync(partyId, model.ReceivingPartyId);
        if (result.IsFailure)
        {
            ModelState.AddModelError(string.Empty, result.Error);
            
            var availablePartiesDtos = await _politicalAllianceService.GetAvailablePartiesForRequestAsync(partyId);
            model.AvailableParties = availablePartiesDtos.Select(p => p.ToViewModel()).ToList();
            return View(model);
        }

        TempData["SuccessMessage"] = "Solicitud de alianza enviada correctamente.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Accept(int id)
    {
        var partyId = (await _currentUserService.GetPoliticalPartyIdAsync())!.Value;
        var result = await _politicalAllianceService.AcceptAllianceRequestAsync(id, partyId);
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
        var partyId = (await _currentUserService.GetPoliticalPartyIdAsync())!.Value;
        var result = await _politicalAllianceService.RejectAllianceRequestAsync(id, partyId);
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
        var partyId = (await _currentUserService.GetPoliticalPartyIdAsync())!.Value;
        var result = await _politicalAllianceService.CancelAllianceRequestAsync(id, partyId);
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

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Terminate(int id)
    {
        var partyId = (await _currentUserService.GetPoliticalPartyIdAsync())!.Value;
        var result = await _politicalAllianceService.TerminateAllianceAsync(id, partyId);
        if (result.IsFailure)
        {
            TempData["ErrorMessage"] = result.Error;
        }
        else
        {
            TempData["SuccessMessage"] = "Alianza terminada correctamente.";
        }

        return RedirectToAction(nameof(Index));
    }
}
