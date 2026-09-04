namespace Application.Dtos.PoliticalParty;

public class CreatePoliticalPartyDto
{
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Acronym { get; set; } = string.Empty;
    public string? LogoUrl { get; set; }
}
