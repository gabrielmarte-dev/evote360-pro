using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Persistence.EntityConfigurations;

public class CandidateConfiguration : IEntityTypeConfiguration<Candidate>
{
    public void Configure(EntityTypeBuilder<Candidate> builder)
    {
        #region Basic Configuration

        builder.ToTable("Candidates");

        builder.HasKey(c => c.Id);

        #endregion

        #region Property Configuration

        builder.Property(c => c.FirstName)
            .IsRequired()
            .HasMaxLength(150);

        builder.Property(c => c.LastName)
            .IsRequired()
            .HasMaxLength(150);

        builder.Property(c => c.PhotoUrl)
            .HasMaxLength(500);

        builder.Property(c => c.IsActive)
            .IsRequired()
            .HasDefaultValue(true);

        builder.Property(c => c.CreatedAt)
            .IsRequired();

        builder.Property(c => c.UpdatedAt)
            .IsRequired();

        #endregion

        #region Relationships

        builder.HasOne<PoliticalParty>()
            .WithMany()
            .HasForeignKey(c => c.PoliticalPartyId)
            .OnDelete(DeleteBehavior.Restrict);

        #endregion
    }
}