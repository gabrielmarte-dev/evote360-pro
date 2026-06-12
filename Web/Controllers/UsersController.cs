using Application.Dtos.User;
using Application.Interfaces;
using Application.ViewModels.User;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace Web.Controllers;

[Authorize(Roles = "Admin")]
public class UsersController : Controller
{
    private readonly IUserService _userService;
    private readonly IPoliticalPartyService _politicalPartyService;

    public UsersController(IUserService userService, IPoliticalPartyService politicalPartyService)
    {
        _userService = userService;
        _politicalPartyService = politicalPartyService;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var dtos = await _userService.GetAllUsersAsync();
        var viewModels = dtos.Select(d => new UserViewModel
        {
            Id = d.Id,
            FirstName = d.FirstName,
            LastName = d.LastName,
            Email = d.Email,
            Username = d.Username,
            Role = d.Role,
            PoliticalPartyId = d.PoliticalPartyId,
            IsActive = d.IsActive
        }).ToList();

        return View(viewModels);
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        await PopulateAvailablePartiesAsync();
        return View(new CreateUserViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateUserViewModel model)
    {
        if (!ModelState.IsValid)
        {
            await PopulateAvailablePartiesAsync();
            return View(model);
        }

        var dto = new CreateUserDto
        {
            FirstName = model.FirstName,
            LastName = model.LastName,
            Email = model.Email,
            Username = model.Username,
            Password = model.Password,
            Role = model.Role,
            PoliticalPartyId = model.PoliticalPartyId
        };

        var result = await _userService.CreateUserAsync(dto);
        if (result.IsFailure)
        {
            await PopulateAvailablePartiesAsync();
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

        var dto = result.Value;
        var model = new EditUserViewModel
        {
            Id = dto.Id,
            FirstName = dto.FirstName,
            LastName = dto.LastName,
            Email = dto.Email,
            Username = dto.Username,
            Role = dto.Role,
            PoliticalPartyId = dto.PoliticalPartyId,
            IsActive = dto.IsActive
        };

        await PopulateAvailablePartiesAsync(id);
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
            await PopulateAvailablePartiesAsync(id);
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
            Role = model.Role,
            PoliticalPartyId = model.PoliticalPartyId,
            IsActive = model.IsActive
        };

        int activeUserId = GetActiveUserId();
        var result = await _userService.UpdateUserAsync(id, dto, activeUserId);
        if (result.IsFailure)
        {
            await PopulateAvailablePartiesAsync(id);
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

    private int GetActiveUserId()
    {
        var claim = User.FindFirst(ClaimTypes.NameIdentifier);
        return claim != null && int.TryParse(claim.Value, out var id) ? id : 0;
    }

    private async Task PopulateAvailablePartiesAsync(int? editingUserId = null)
    {
        var users = await _userService.GetAllUsersAsync();
        var parties = await _politicalPartyService.GetAllPartiesAsync();

        var assignedPartyIds = users
            .Where(u => u.Role == Domain.Enums.UserRole.Leader && u.PoliticalPartyId.HasValue && u.Id != editingUserId)
            .Select(u => u.PoliticalPartyId!.Value)
            .ToHashSet();

        var availableParties = parties
            .Where(p => p.IsActive && !assignedPartyIds.Contains(p.Id))
            .ToList();

        ViewBag.AvailableParties = availableParties;
    }
}
