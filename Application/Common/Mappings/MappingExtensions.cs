using Application.Dtos.User;
using Application.Dtos.PoliticalAlliance;
using Application.Dtos.PoliticalParty;
using Application.Dtos.Candidate;
using Application.Dtos.CandidateOfficeAssignment;
using Application.ViewModels.User;
using Application.ViewModels.PoliticalAlliance;
using Application.ViewModels.PoliticalParty;
using Application.ViewModels.Candidate;
using Application.ViewModels.CandidateOfficeAssignment;

namespace Application.Common.Mappings;

public static class MappingExtensions
{

    public static UserViewModel ToViewModel(this UserDto dto)
    {
        return new UserViewModel
        {
            Id = dto.Id,
            FirstName = dto.FirstName,
            LastName = dto.LastName,
            Email = dto.Email,
            Username = dto.Username,
            Role = dto.Role,
            PoliticalPartyId = dto.PoliticalPartyId,
            IsActive = dto.IsActive
        };
    }

    public static EditUserViewModel ToEditViewModel(this UserDto dto)
    {
        return new EditUserViewModel
        {
            Id = dto.Id,
            FirstName = dto.FirstName,
            LastName = dto.LastName,
            Email = dto.Email,
            Username = dto.Username,
            Role = dto.Role,
            PoliticalPartyId = dto.PoliticalPartyId,
            IsActive = dto.IsActive
        };
    }

    public static PoliticalAllianceViewModel ToViewModel(this PoliticalAllianceDto dto)
    {
        return new PoliticalAllianceViewModel
        {
            Id = dto.Id,
            RequestingPartyId = dto.RequestingPartyId,
            RequestingPartyName = dto.RequestingPartyName,
            RequestingPartyAcronym = dto.RequestingPartyAcronym,
            RequestingPartyLogoUrl = dto.RequestingPartyLogoUrl,
            ReceivingPartyId = dto.ReceivingPartyId,
            ReceivingPartyName = dto.ReceivingPartyName,
            ReceivingPartyAcronym = dto.ReceivingPartyAcronym,
            ReceivingPartyLogoUrl = dto.ReceivingPartyLogoUrl,
            Status = dto.Status,
            StatusDescription = dto.StatusDescription,
            RequestedAt = dto.RequestedAt,
            RespondedAt = dto.RespondedAt,
            IsActive = dto.IsActive
        };
    }

    public static PoliticalPartyViewModel ToViewModel(this PoliticalPartyDto dto)
    {
        return new PoliticalPartyViewModel
        {
            Id = dto.Id,
            Name = dto.Name,
            Acronym = dto.Acronym,
            Description = dto.Description,
            LogoUrl = dto.LogoUrl,
            IsActive = dto.IsActive,
            CreatedAt = dto.CreatedAt,
            UpdatedAt = dto.UpdatedAt
        };
    }

    public static CandidateViewModel ToViewModel(this CandidateDto dto)
    {
        return new CandidateViewModel
        {
            Id = dto.Id,
            PoliticalPartyId = dto.PoliticalPartyId,
            FirstName = dto.FirstName,
            LastName = dto.LastName,
            PhotoUrl = dto.PhotoUrl,
            IsActive = dto.IsActive,
            CreatedAt = dto.CreatedAt,
            UpdatedAt = dto.UpdatedAt
        };
    }

    public static EditCandidateViewModel ToEditViewModel(this CandidateDto dto)
    {
        return new EditCandidateViewModel
        {
            Id = dto.Id,
            FirstName = dto.FirstName,
            LastName = dto.LastName,
            PhotoUrl = dto.PhotoUrl,
            IsActive = dto.IsActive
        };
    }

    public static CandidateOfficeAssignmentViewModel ToViewModel(this CandidateOfficeAssignmentDto dto)
    {
        return new CandidateOfficeAssignmentViewModel
        {
            Id = dto.Id,
            NominatingPartyId = dto.NominatingPartyId,
            NominatingPartyName = dto.NominatingPartyName,
            NominatingPartyAcronym = dto.NominatingPartyAcronym,
            CandidateId = dto.CandidateId,
            CandidateFullName = dto.CandidateFullName,
            CandidatePhotoUrl = dto.CandidatePhotoUrl,
            ElectiveOfficeId = dto.ElectiveOfficeId,
            ElectiveOfficeName = dto.ElectiveOfficeName,
            CandidacyType = dto.CandidacyType,
            PoliticalAllianceId = dto.PoliticalAllianceId,
            OriginAssignmentId = dto.OriginAssignmentId,
            IsActive = dto.IsActive,
            AssignedAt = dto.AssignedAt,
            RemovedAt = dto.RemovedAt
        };
    }
}
