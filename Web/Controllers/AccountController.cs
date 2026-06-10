using System.Security.Claims;
using Application.Interfaces;
using Application.ViewModels.Account;
using Domain.Enums;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;

namespace Web.Controllers;

public class AccountController : Controller
{
    private readonly IUserService _userService;

    public AccountController(IUserService userService)
    {
        _userService = userService;
    }

    [HttpGet]
    public IActionResult Login()
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToHomeBasedOnRole();
        }
        return View(new LoginViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result = await _userService.AuthenticateAsync(model.Username, model.Password);
        if (result.IsFailure)
        {
            ModelState.AddModelError(string.Empty, result.Error);
            return View(model);
        }

        var user = result.Value;
        var claims = new List<Claim>
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(ClaimTypes.Name, $"{user.FirstName} {user.LastName}"),
            new Claim(ClaimTypes.Email, user.Email),
            new Claim(ClaimTypes.Role, user.Role.ToString()),
            new Claim("PoliticalPartyId", user.PoliticalPartyId?.ToString() ?? "")
        };

        var claimsIdentity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        var authProperties = new AuthenticationProperties
        {
            IsPersistent = true,
            ExpiresUtc = DateTimeOffset.UtcNow.AddHours(2)
        };

        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme, 
            new ClaimsPrincipal(claimsIdentity), 
            authProperties);

        return RedirectToHomeBasedOnRole(user.Role);
    }

    [HttpPost]
    [HttpGet]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction("Login");
    }

    [HttpGet]
    public IActionResult AccessDenied()
    {
        return View();
    }

    private IActionResult RedirectToHomeBasedOnRole()
    {
        if (User.IsInRole(UserRole.Admin.ToString()))
        {
            return RedirectToAction("Index", "Home");
        }
        if (User.IsInRole(UserRole.Leader.ToString()))
        {
            return RedirectToAction("Index", "Dirigente");
        }
        return RedirectToAction("Index", "Home");
    }

    private IActionResult RedirectToHomeBasedOnRole(UserRole role)
    {
        if (role == UserRole.Admin)
        {
            return RedirectToAction("Index", "Home");
        }
        if (role == UserRole.Leader)
        {
            return RedirectToAction("Index", "Dirigente");
        }
        return RedirectToAction("Index", "Home");
    }
}
