namespace Application.Dtos.Email;

public class VotingSummaryEmailDto
{
    public required string Email { get; set; }
    public required string Name { get; set; }
    public required string SummaryText { get; set; }
}
