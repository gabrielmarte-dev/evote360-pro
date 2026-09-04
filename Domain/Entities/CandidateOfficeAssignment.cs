using Domain.Enums;

namespace Domain.Entities;

public class CandidateOfficeAssignment
{
    public int Id { get; set; }
    public int NominatingPartyId { get; set; }
    public int CandidateId { get; set; }
    public int ElectiveOfficeId { get; set; }
    public CandidacyType CandidacyType { get; set; }
    public int? PoliticalAllianceId { get; set; }
    public int? OriginAssignmentId { get; set; }
    public bool IsActive { get; set; }
    public DateTime AssignedAt { get; set; }
    public DateTime? RemovedAt { get; set; }
}