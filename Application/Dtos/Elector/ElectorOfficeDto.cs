namespace Application.Dtos.Elector;

public class ElectorOfficeDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public int PartiesCount { get; set; }
    public int CandidatesCount { get; set; }
    public bool IsVoted { get; set; }
}
