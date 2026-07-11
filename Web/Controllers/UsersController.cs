using Application.Dtos.User;
using Application.Interfaces.PoliticalOrganizations;
using Application.ViewModels.User;
using Application.Common.Mappings;
using Domain.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using Application.Interfaces.IdentityAndAccess;

namespace Web.Controllers;

[Authorize(Roles = "Admin")]
public class UsersController : Controller
{
    private readonly IUserService _userService;
    private readonly ILeaderAssignmentService _leaderAssignmentService;
    private readonly IElectionRepository _electionRepository;

    public UsersController(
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
        var dtos = await _userService.GetAllUsersAsync();
        var viewModels = dtos.Select(d => d.ToViewModel()).ToList();

        var activeElection = await _electionRepository.GetActiveElectionAsync();
        ViewBag.IsElectionActive = activeElection != null;

        return View(viewModels);
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var model = new CreateUserViewModel();
        await PopulateAvailablePartiesAsync(createModel: model);

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateUserViewModel model)
    {
        if (!ModelState.IsValid)
        {
            await PopulateAvailablePartiesAsync(createModel: model);
            return View(model);
        }

        var dto = new CreateUserDto
        {
            FirstName = model.FirstName,
            LastName = model.LastName,
            Email = model.Email,
            Username = model.Username,
            Password = model.Password,
            ConfirmPassword = model.ConfirmPassword,
            Role = model.Role,
            PoliticalPartyId = model.PoliticalPartyId
        };

        var result = await _userService.CreateUserAsync(dto);
        if (result.IsFailure)
        {
            await PopulateAvailablePartiesAsync(createModel: model);
            ModelState.AddModelError(string.Empty, result.Error);
            return View(model);
        }

        TempData["SuccessMessage"] = "Usuario creado correctamente.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var result = await _userService.GetUserByIdAsync(id);
        if (result.IsFailure)
        {
            return NotFound(result.Error);
        }

        var model = result.Value.ToEditViewModel();
        await PopulateAvailablePartiesAsync(editingUserId: id, editModel: model);

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, EditUserViewModel model)
    {
        if (id != model.Id)
        {
            return BadRequest();
        }

        if (!ModelState.IsValid)
        {
            await PopulateAvailablePartiesAsync(editingUserId: id, editModel: model);
            return View(model);
        }

        var dto = new UpdateUserDto
        {
            Id = model.Id,
            FirstName = model.FirstName,
            LastName = model.LastName,
            Email = model.Email,
            Username = model.Username,
            Password = model.Password,
            ConfirmPassword = model.ConfirmPassword,
            Role = model.Role,
            PoliticalPartyId = model.PoliticalPartyId,
            IsActive = model.IsActive
        };

        int activeUserId = GetActiveUserId();
        var result = await _userService.UpdateUserAsync(id, dto, activeUserId);
        if (result.IsFailure)
        {
            await PopulateAvailablePartiesAsync(editingUserId: id, editModel: model);
            ModelState.AddModelError(string.Empty, result.Error);
            return View(model);
        }

        TempData["SuccessMessage"] = "Usuario actualizado correctamente.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        int activeUserId = GetActiveUserId();
        var result = await _userService.DeleteLogicalAsync(id, activeUserId);
        if (result.IsFailure)
        {
            TempData["ErrorMessage"] = result.Error;
        }
        else
        {
            TempData["SuccessMessage"] = "Usuario desactivado correctamente.";
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Activate(int id)
    {
        var userResult = await _userService.GetUserByIdAsync(id);
        if (userResult.IsFailure)
        {
            TempData["ErrorMessage"] = userResult.Error;
            return RedirectToAction(nameof(Index));
        }

        var dto = new UpdateUserDto
        {
            Id = userResult.Value.Id,
            FirstName = userResult.Value.FirstName,
            LastName = userResult.Value.LastName,
            Email = userResult.Value.Email,
            Username = userResult.Value.Username,
            Role = userResult.Value.Role,
            PoliticalPartyId = userResult.Value.PoliticalPartyId,
            IsActive = true
        };

        int activeUserId = GetActiveUserId();
        var result = await _userService.UpdateUserAsync(id, dto, activeUserId);
        if (result.IsFailure)
        {
            TempData["ErrorMessage"] = result.Error;
        }
        else
        {
            TempData["SuccessMessage"] = "Usuario activado correctamente.";
        }

        return RedirectToAction(nameof(Index));
    }

    private int GetActiveUserId()
    {
        var claim = User.FindFirst(ClaimTypes.NameIdentifier);
        return claim != null && int.TryParse(claim.Value, out var id) ? id : 0;
    }

    private async Task PopulateAvailablePartiesAsync(int? editingUserId = null, CreateUserViewModel? createModel = null, EditUserViewModel? editModel = null)
    {
        var parties = await _leaderAssignmentService.GetAvailablePartiesForLeadersAsync(editingUserId);
        var partyViewModels = parties.Select(p => p.ToViewModel()).ToList();

        if (createModel != null)
        {
            createModel.AvailableParties = partyViewModels;
        }
        if (editModel != null)
        {
            editModel.AvailableParties = partyViewModels;
        }
    }
}
