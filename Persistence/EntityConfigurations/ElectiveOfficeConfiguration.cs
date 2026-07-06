using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Persistence.EntityConfigurations;

public class ElectiveOfficeConfiguration : IEntityTypeConfiguration<ElectiveOffice>
{
    public void Configure(EntityTypeBuilder<ElectiveOffice> builder)
    {
        #region Basic Configuration
        builder.ToTable("ElectiveOffices");

        builder.HasKey(eo => eo.Id);
        #endregion

        #region Property Configuration
        builder.Property(eo => eo.Name)
            .IsRequired()
            .HasMaxLength(150);

        builder.Property(eo => eo.Description)
            .IsRequired()
            .HasMaxLength(500);

        builder.Property(eo => eo.IsActive)
            .IsRequired()
            .HasDefaultValue(true);

        builder.Property(eo => eo.CreatedAt)
            .IsRequired();

        builder.Property(eo => eo.UpdatedAt)
            .IsRequired();
        #endregion

        #region Relationships
        // Indexes
        builder.HasIndex(eo => eo.Name)
            .IsUnique();
        #endregion
    }
}
