using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Persistence.EntityConfigurations;

public class ElectionParticipationConfiguration : IEntityTypeConfiguration<ElectionParticipation>
{
    public void Configure(EntityTypeBuilder<ElectionParticipation> builder)
    {
        #region Basic Configuration
        builder.ToTable("ElectionParticipations");

        builder.HasKey(ep => ep.Id);
        #endregion

        #region Property Configuration
        builder.Property(ep => ep.OcrValidated)
            .IsRequired()
            .HasDefaultValue(false);

        builder.Property(ep => ep.CodeValidated)
            .IsRequired()
            .HasDefaultValue(false);

        builder.Property(ep => ep.VotingCompleted)
            .IsRequired()
            .HasDefaultValue(false);

        builder.Property(ep => ep.SummarySent)
            .IsRequired()
            .HasDefaultValue(false);

        builder.Property(ep => ep.StartedAt)
            .IsRequired();
        #endregion

        #region Relationships
        // Indexes
        builder.HasIndex(ep => new { ep.CitizenId, ep.ElectionId })
            .IsUnique();

        // Relationships
        builder.HasOne<Citizen>()
            .WithMany()
            .HasForeignKey(ep => ep.CitizenId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Election>()
            .WithMany()
            .HasForeignKey(ep => ep.ElectionId)
            .OnDelete(DeleteBehavior.Restrict);
        #endregion
    }
}
