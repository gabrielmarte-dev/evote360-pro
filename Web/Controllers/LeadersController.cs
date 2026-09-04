using Application.Interfaces.PoliticalOrganizations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace Web.Controllers;

[Authorize(Roles = "Leader")]
public class LeadersController : Controller
{
    private readonly ILeadersService _leadersService;

    public LeadersController(ILeadersService leadersService)
    {
        _leadersService = leadersService;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        int userId = GetActiveUserId();
        var viewModel = await _leadersService.GetDashboardAsync(userId);

        if (viewModel == null)
        {
            return Challenge();
        }

        return View(viewModel);
    }

    private int GetActiveUserId()
    {
        var claim = User.FindFirst(ClaimTypes.NameIdentifier);
        return claim != null && int.TryParse(claim.Value, out var id) ? id : 0;
    }
}