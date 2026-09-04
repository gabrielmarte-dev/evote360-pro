using Domain.Enums;

namespace Application.ViewModels.User;

public class UserViewModel
{
    public int Id { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Username { get; set; } = string.Empty;
    public UserRole Role { get; set; }
    public int? PoliticalPartyId { get; set; }
    public bool IsActive { get; set; }
}
