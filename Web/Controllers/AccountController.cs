using Application.Interfaces.IdentityAndAccess;
using Application.ViewModels.Account;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Web.Security;

namespace Web.Controllers;

public class AccountController : Controller
{
    private readonly IUserService _userService;
    private readonly AuthOptions _authOptions;
    private readonly IUserRedirectService _redirectService;

    public AccountController(IUserService userService, IOptions<AuthOptions> authOptions, IUserRedirectService redirectService)
    {
        _userService = userService;
        _authOptions = authOptions.Value;
        _redirectService = redirectService;
    }

    [HttpGet]
    public IActionResult Login()
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            var (action, controller) = _redirectService.GetRedirectRoute(User);
            return RedirectToAction(action, controller);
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
        var principal = ClaimsPrincipalFactory.Create(user);

        var authProperties = new AuthenticationProperties
        {
            IsPersistent = true,
            ExpiresUtc = DateTimeOffset.UtcNow.AddHours(_authOptions.SessionDurationHours)
        };

        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            principal,
            authProperties);

        var (action, controller) = _redirectService.GetRedirectRoute(user.Role);
        return RedirectToAction(action, controller);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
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

}
