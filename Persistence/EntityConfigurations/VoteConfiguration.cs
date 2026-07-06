using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Persistence.EntityConfigurations;

public class VoteConfiguration : IEntityTypeConfiguration<Vote>
{
    public void Configure(EntityTypeBuilder<Vote> builder)
    {
        #region Basic Configuration
        builder.ToTable("Votes");

        builder.HasKey(v => v.Id);
        #endregion

        #region Property Configuration
        builder.Property(v => v.AnonymousBallotId)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(v => v.IsNoneOption)
            .IsRequired()
            .HasDefaultValue(false);

        builder.Property(v => v.SelectedAt)
            .IsRequired();
        #endregion

        #region Relationships
        builder.HasOne<AnonymousBallot>()
            .WithMany()
            .HasForeignKey(v => v.AnonymousBallotId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Election>()
            .WithMany()
            .HasForeignKey(v => v.ElectionId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<ElectiveOffice>()
            .WithMany()
            .HasForeignKey(v => v.ElectiveOfficeId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Candidate>()
            .WithMany()
            .HasForeignKey(v => v.CandidateId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<PoliticalParty>()
            .WithMany()
            .HasForeignKey(v => v.PoliticalPartyId)
            .OnDelete(DeleteBehavior.Restrict);
        #endregion
    }
}
