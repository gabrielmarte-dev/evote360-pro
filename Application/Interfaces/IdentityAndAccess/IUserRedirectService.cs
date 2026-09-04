using Domain.Enums;
using System.Security.Claims;

namespace Application.Interfaces.IdentityAndAccess;

public interface IUserRedirectService
{
    (string ActionName, string ControllerName) GetRedirectRoute(UserRole role);
    (string ActionName, string ControllerName) GetRedirectRoute(ClaimsPrincipal user);
}
