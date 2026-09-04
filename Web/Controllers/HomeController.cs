using Application.Interfaces.IdentityAndAccess;
using Microsoft.AspNetCore.Mvc;

namespace Web.Controllers;


public class HomeController : Controller
{
    private readonly IUserRedirectService _redirectService;

    public HomeController(IUserRedirectService redirectService)
    {
        _redirectService = redirectService;
    }

    public IActionResult Index()
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            var (action, controller) = _redirectService.GetRedirectRoute(User);
            if (controller != "Home" || action != "Index")
            {
                return RedirectToAction(action, controller);
            }
        }
        return RedirectToAction("Index", "Elector");
    }
}
