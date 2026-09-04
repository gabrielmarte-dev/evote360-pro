using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Persistence.EntityConfigurations;

public class VoterVerificationCodeConfiguration : IEntityTypeConfiguration<VoterVerificationCode>
{
    public void Configure(EntityTypeBuilder<VoterVerificationCode> builder)
    {
        #region Basic Configuration
        builder.ToTable("VoterVerificationCodes");

        builder.HasKey(vvc => vvc.Id);
        #endregion

        #region Property Configuration
        builder.Property(vvc => vvc.CodeHash)
            .IsRequired()
            .HasMaxLength(256);
        builder.Property(vvc => vvc.GeneratedAt)
            .IsRequired();

        builder.Property(vvc => vvc.ExpiresAt)
            .IsRequired();

        builder.Property(vvc => vvc.IsUsed)
            .IsRequired()
            .HasDefaultValue(false);
        #endregion

        #region Relationships
        builder.HasOne<Citizen>()
            .WithMany()
            .HasForeignKey(vvc => vvc.CitizenId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Election>()
            .WithMany()
            .HasForeignKey(vvc => vvc.ElectionId)
            .OnDelete(DeleteBehavior.Restrict);
        #endregion
    }
}
