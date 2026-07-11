using System.Security.Claims;
using Application.Dtos.User;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace Web.Security;

public static class ClaimsPrincipalFactory
{
    public static ClaimsPrincipal Create(UserDto user)
    {
        var claims = new List<Claim>
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(ClaimTypes.Name, $"{user.FirstName} {user.LastName}"),
            new Claim(ClaimTypes.Email, user.Email),
            new Claim(ClaimTypes.Role, user.Role.ToString())
        };

        if (user.PoliticalPartyId.HasValue)
        {
            claims.Add(new Claim("PoliticalPartyId", user.PoliticalPartyId.Value.ToString()));
        }

        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        return new ClaimsPrincipal(identity);
    }
}