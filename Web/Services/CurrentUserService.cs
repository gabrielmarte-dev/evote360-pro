using Application.Interfaces.IdentityAndAccess;
using Application.Interfaces.PoliticalOrganizations;
using System.Security.Claims;

namespace Web.Services;

public class CurrentUserService : ICurrentUserService
{
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly ILeaderAssignmentService _leaderAssignmentService;

    public CurrentUserService(
        IHttpContextAccessor httpContextAccessor,
        ILeaderAssignmentService leaderAssignmentService)
    {
        _httpContextAccessor = httpContextAccessor;
        _leaderAssignmentService = leaderAssignmentService;
    }

    public int? GetUserId()
    {
        var claim = _httpContextAccessor.HttpContext?.User.FindFirst(ClaimTypes.NameIdentifier);
        return claim != null && int.TryParse(claim.Value, out var userId) ? userId : null;
    }

    public async Task<int?> GetPoliticalPartyIdAsync()
    {
        var userId = GetUserId();
        if (!userId.HasValue) return null;

        var httpContext = _httpContextAccessor.HttpContext;
        if (httpContext != null && httpContext.Items.TryGetValue("LeaderPartyId", out var cachedPartyId) && cachedPartyId is int partyId)
        {
            return partyId;
        }

        var resolvedPartyId = await _leaderAssignmentService.GetPoliticalPartyIdByUserIdAsync(userId.Value);
        if (httpContext != null && resolvedPartyId.HasValue)
        {
            httpContext.Items["LeaderPartyId"] = resolvedPartyId.Value;
        }

        return resolvedPartyId;
    }
}
