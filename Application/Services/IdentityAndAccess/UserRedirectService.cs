using Application.Interfaces.IdentityAndAccess;
using Domain.Enums;
using System.Security.Claims;

namespace Application.Services.IdentityAndAccess;

public class UserRedirectService : IUserRedirectService
{
    public (string ActionName, string ControllerName) GetRedirectRoute(UserRole role)
    {
        return role switch
        {
            UserRole.Admin => ("Index", "Admin"),
            UserRole.Leader => ("Index", "Leaders"),
            _ => ("Index", "Home")
        };
    }

    public (string ActionName, string ControllerName) GetRedirectRoute(ClaimsPrincipal user)
    {
        var roleClaim = user.FindFirstValue(ClaimTypes.Role);
        return Enum.TryParse<UserRole>(roleClaim, out var role)
            ? GetRedirectRoute(role)
            : ("Index", "Home");
    }
}
