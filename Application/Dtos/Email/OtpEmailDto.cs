namespace Application.Dtos.Email;

public class OtpEmailDto
{
    public required string Email { get; set; }
    public required string Name { get; set; }
    public required string Code { get; set; }
}
