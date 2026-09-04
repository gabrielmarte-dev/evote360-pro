namespace Application.Interfaces.IdentityAndAccess;

public interface ICurrentUserService
{
    int? GetUserId();
    Task<int?> GetPoliticalPartyIdAsync();
}
