using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Persistence.EntityConfigurations;

public class CandidateOfficeAssignmentConfiguration : IEntityTypeConfiguration<CandidateOfficeAssignment>
{
    public void Configure(EntityTypeBuilder<CandidateOfficeAssignment> builder)
    {
        #region Basic Configuration
        builder.ToTable("CandidateOfficeAssignments");

        builder.HasKey(coa => coa.Id);
        #endregion

        #region Property Configuration
        builder.Property(coa => coa.CandidacyType)
            .IsRequired();

        builder.Property(coa => coa.IsActive)
            .IsRequired()
            .HasDefaultValue(true);

        builder.Property(coa => coa.AssignedAt)
            .IsRequired();
        #endregion

        #region Relationships
        builder.HasOne<PoliticalParty>()
            .WithMany()
            .HasForeignKey(coa => coa.NominatingPartyId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Candidate>()
            .WithMany()
            .HasForeignKey(coa => coa.CandidateId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<ElectiveOffice>()
            .WithMany()
            .HasForeignKey(coa => coa.ElectiveOfficeId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<PoliticalAlliance>()
            .WithMany()
            .HasForeignKey(coa => coa.PoliticalAllianceId)
            .OnDelete(DeleteBehavior.Restrict);

        // Self-referencing recursive relationship for origin assignment (allied candidacy origin)
        builder.HasOne<CandidateOfficeAssignment>()
            .WithMany()
            .HasForeignKey(coa => coa.OriginAssignmentId)
            .OnDelete(DeleteBehavior.Restrict);
        #endregion
    }
}
