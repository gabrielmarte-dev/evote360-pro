using Domain.Enums;
using System;

namespace Application.ViewModels.PoliticalAlliance;

public class PoliticalAllianceViewModel
{
    public int Id { get; set; }
    public int RequestingPartyId { get; set; }
    public string RequestingPartyName { get; set; } = string.Empty;
    public string RequestingPartyAcronym { get; set; } = string.Empty;
    public string? RequestingPartyLogoUrl { get; set; }
    public int ReceivingPartyId { get; set; }
    public string ReceivingPartyName { get; set; } = string.Empty;
    public string ReceivingPartyAcronym { get; set; } = string.Empty;
    public string? ReceivingPartyLogoUrl { get; set; }
    public AllianceStatus Status { get; set; }
    public string StatusDescription { get; set; } = string.Empty;
    public DateTime RequestedAt { get; set; }
    public DateTime? RespondedAt { get; set; }
    public bool IsActive { get; set; }
}
