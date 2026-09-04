using Domain.Enums;

namespace Domain.Entities;

public class PoliticalAlliance
{
    public int Id { get; set; }
    public int RequestingPartyId { get; set; }
    public int ReceivingPartyId { get; set; }
    public AllianceStatus Status { get; set; }
    public DateTime RequestedAt { get; set; }
    public DateTime? RespondedAt { get; set; }
    public bool IsActive { get; set; }
}