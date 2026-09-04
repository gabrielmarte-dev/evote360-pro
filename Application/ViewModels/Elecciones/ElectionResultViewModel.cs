using System;
using System.Collections.Generic;

namespace Application.ViewModels.Elecciones;

public class ElectionResultViewModel
{
    public int ElectionId { get; set; }
    public string ElectionName { get; set; } = null!;
    public string? ElectionDescription { get; set; }
    public DateTime? CreatedAt { get; set; }
    public DateTime? ActivatedAt { get; set; }
    public DateTime? FinalizedAt { get; set; }
    public List<OfficeResultViewModel> OfficeResults { get; set; } = new();
}

public class OfficeResultViewModel
{
    public int ElectiveOfficeId { get; set; }
    public string ElectiveOfficeName { get; set; } = null!;
    public int TotalVotes { get; set; }
    public string WinnerName { get; set; } = null!;
    public string? WinnerParty { get; set; }
    public string? WinnerPhotoUrl { get; set; }
    public bool IsTie { get; set; }
    public List<OptionResultViewModel> Options { get; set; } = new();
}

public class OptionResultViewModel
{
    public int? CandidateId { get; set; }
    public string CandidateName { get; set; } = null!;
    public string? PoliticalPartyName { get; set; }
    public string? PoliticalPartyAcronym { get; set; }
    public string? PoliticalPartyLogoUrl { get; set; }
    public string? CandidatePhotoUrl { get; set; }
    public bool IsNoneOption { get; set; }
    public int VotesCount { get; set; }
    public double Percentage { get; set; }
}
