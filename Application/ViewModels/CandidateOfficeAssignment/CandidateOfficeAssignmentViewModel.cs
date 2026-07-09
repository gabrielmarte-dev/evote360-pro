using Domain.Enums;
using System;

namespace Application.ViewModels.CandidateOfficeAssignment;

public class CandidateOfficeAssignmentViewModel
{
    public int Id { get; set; }
    public int NominatingPartyId { get; set; }
    public string NominatingPartyName { get; set; } = string.Empty;
    public string NominatingPartyAcronym { get; set; } = string.Empty;
    public int CandidateId { get; set; }
    public string CandidateFullName { get; set; } = string.Empty;
    public string? CandidatePhotoUrl { get; set; }
    public int ElectiveOfficeId { get; set; }
    public string ElectiveOfficeName { get; set; } = string.Empty;
    public CandidacyType CandidacyType { get; set; }
    public int? PoliticalAllianceId { get; set; }
    public int? OriginAssignmentId { get; set; }
    public bool IsActive { get; set; }
    public DateTime AssignedAt { get; set; }
    public DateTime? RemovedAt { get; set; }
}
