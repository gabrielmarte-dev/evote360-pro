using Application.Interfaces.IdentityAndAccess;
using Application.Interfaces.PoliticalOrganizations;
using Application.ViewModels.Leader;
using Domain.Enums;
using Domain.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Web.Controllers;

[Authorize(Roles = "Admin")]
public class LeaderAssignmentsController : Controller
{
    private readonly IUserService _userService;
    private readonly ILeaderAssignmentService _leaderAssignmentService;
    private readonly IElectionRepository _electionRepository;

    public LeaderAssignmentsController(
        IUserService userService,
        ILeaderAssignmentService leaderAssignmentService,
        IElectionRepository electionRepository)
    {
        _userService = userService;
        _leaderAssignmentService = leaderAssignmentService;
        _electionRepository = electionRepository;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var assignments = await _leaderAssignmentService.GetLeaderAssignmentsAsync();
        var activeElection = await _electionRepository.GetActiveElectionAsync();

        ViewBag.IsElectionActive = activeElection != null;

        var viewModels = assignments.Select(a => new LeaderAssignmentViewModel
        {
            LeaderId = a.LeaderId,
            LeaderFullName = a.LeaderFullName,
            Username = a.Username,
            PartyId = a.PartyId,
            PartyName = a.PartyName,
            PartyAcronym = a.PartyAcronym,
            IsLeaderActive = a.IsLeaderActive,
            IsPartyActive = a.IsPartyActive
        }).ToList();

        return View(viewModels);
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var activeElection = await _electionRepository.GetActiveElectionAsync();
        if (activeElection != null)
        {
            TempData["ErrorMessage"] = "No se pueden modificar asignaciones de dirigentes políticos mientras exista una elección activa.";
            return RedirectToAction(nameof(Index));
        }

        var model = new CreateLeaderAssignmentViewModel();
        await PopulateAvailableDropdownsAsync(model);

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateLeaderAssignmentViewModel model)
    {
        var activeElection = await _electionRepository.GetActiveElectionAsync();
        if (activeElection != null)
        {
            TempData["ErrorMessage"] = "No se pueden modificar asignaciones de dirigentes políticos mientras exista una elección activa.";
            return RedirectToAction(nameof(Index));
        }

        if (!ModelState.IsValid)
        {
            await PopulateAvailableDropdownsAsync(model);
            return View(model);
        }

        var result = await _leaderAssignmentService.AssignLeaderAsync(model.LeaderId, model.PartyId);
        if (result.IsFailure)
        {
            ModelState.AddModelError(string.Empty, result.Error);
            await PopulateAvailableDropdownsAsync(model);
            return View(model);
        }

        TempData["SuccessMessage"] = "Dirigente político asignado correctamente.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Remove(int leaderId)
    {
        var activeElection = await _electionRepository.GetActiveElectionAsync();
        if (activeElection != null)
        {
            TempData["ErrorMessage"] = "No se pueden modificar asignaciones de dirigentes políticos mientras exista una elección activa.";
            return RedirectToAction(nameof(Index));
        }

        var result = await _leaderAssignmentService.RemoveAssignmentAsync(leaderId);
        if (result.IsFailure)
        {
            TempData["ErrorMessage"] = result.Error;
        }
        else
        {
            TempData["SuccessMessage"] = "Asignación eliminada correctamente.";
        }

        return RedirectToAction(nameof(Index));
    }

    private async Task PopulateAvailableDropdownsAsync(CreateLeaderAssignmentViewModel model)
    {
        var allUsers = await _userService.GetAllUsersAsync();
        var availableLeaders = allUsers
            .Where(u => u.Role == UserRole.Leader && u.IsActive && u.PoliticalPartyId == null)
            .Select(u => new SelectListItem
            {
                Value = u.Id.ToString(),
                Text = $"{u.FirstName} {u.LastName} ({u.Username})"
            })
            .ToList();

        var availableParties = await _leaderAssignmentService.GetAvailablePartiesForLeadersAsync();
        var availablePartiesItems = availableParties
            .Select(p => new SelectListItem
            {
                Value = p.Id.ToString(),
                Text = $"{p.Name} ({p.Acronym})"
            })
            .ToList();

        model.AvailableLeaders = availableLeaders;
        model.AvailableParties = availablePartiesItems;
    }
}
