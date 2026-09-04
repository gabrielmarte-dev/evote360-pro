using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Persistence.EntityConfigurations;

public class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        #region Basic Configuration
        builder.ToTable("Users");

        builder.HasKey(u => u.Id);
        #endregion

        #region Property Configuration
        builder.Property(u => u.FirstName)
            .IsRequired()
            .HasMaxLength(150);

        builder.Property(u => u.LastName)
            .IsRequired()
            .HasMaxLength(150);

        builder.Property(u => u.Email)
            .IsRequired()
            .HasMaxLength(256);

        builder.Property(u => u.Username)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(u => u.PasswordHash)
            .IsRequired()
            .HasMaxLength(256);

        builder.Property(u => u.Role)
            .IsRequired();

        builder.Property(u => u.IsActive)
            .IsRequired()
            .HasDefaultValue(true);

        builder.Property(u => u.CreatedAt)
            .IsRequired();

        builder.Property(u => u.UpdatedAt)
            .IsRequired();
        #endregion

        #region Relationships
        // Indexes
        builder.HasIndex(u => u.Username)
            .IsUnique();

        // Filtered unique index to allow multiple null PoliticalPartyId values (for Admins)
        builder.HasIndex(u => u.PoliticalPartyId)
            .IsUnique()
            .HasFilter("[PoliticalPartyId] IS NOT NULL");

        // Relationships
        builder.HasOne<PoliticalParty>()
            .WithMany()
            .HasForeignKey(u => u.PoliticalPartyId)
            .OnDelete(DeleteBehavior.Restrict);
        #endregion
    }
}
