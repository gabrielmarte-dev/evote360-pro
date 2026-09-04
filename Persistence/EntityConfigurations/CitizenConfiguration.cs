using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Persistence.EntityConfigurations;

public class CitizenConfiguration : IEntityTypeConfiguration<Citizen>
{
    public void Configure(EntityTypeBuilder<Citizen> builder)
    {
        #region Basic Configuration
        builder.ToTable("Citizens");

        builder.HasKey(c => c.Id);
        #endregion

        #region Property Configuration
        builder.Property(c => c.FirstName)
            .IsRequired()
            .HasMaxLength(150);

        builder.Property(c => c.LastName)
            .IsRequired()
            .HasMaxLength(150);

        builder.Property(c => c.Email)
            .IsRequired()
            .HasMaxLength(256);

        builder.Property(c => c.IdentityDocumentNumber)
            .IsRequired()
            .HasMaxLength(20);

        builder.Property(c => c.IsActive)
            .IsRequired()
            .HasDefaultValue(true);

        builder.Property(c => c.CreatedAt)
            .IsRequired();

        builder.Property(c => c.UpdatedAt)
            .IsRequired();
        #endregion

        #region Relationships
        // Indexes
        builder.HasIndex(c => c.IdentityDocumentNumber)
            .IsUnique();

        builder.HasIndex(c => c.Email)
            .IsUnique();
        #endregion
    }
}
