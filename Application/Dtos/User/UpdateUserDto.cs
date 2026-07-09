using Domain.Enums;

namespace Application.Dtos.User;

public class UpdateUserDto
{
    public int Id { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Username { get; set; } = string.Empty;
    public string? Password { get; set; }
    public string? ConfirmPassword { get; set; }
    public UserRole Role { get; set; }
    public int? PoliticalPartyId { get; set; }
    public bool IsActive { get; set; }
}
