using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Persistence.EntityConfigurations;

public class PoliticalAllianceConfiguration : IEntityTypeConfiguration<PoliticalAlliance>
{
    public void Configure(EntityTypeBuilder<PoliticalAlliance> builder)
    {
        #region Basic Configuration
        builder.ToTable("PoliticalAlliances");

        builder.HasKey(pa => pa.Id);
        #endregion

        #region Property Configuration
        builder.Property(pa => pa.Status)
            .IsRequired();

        builder.Property(pa => pa.RequestedAt)
            .IsRequired();

        builder.Property(pa => pa.IsActive)
            .IsRequired()
            .HasDefaultValue(true);
        #endregion

        #region Relationships
        builder.HasOne<PoliticalParty>()
            .WithMany()
            .HasForeignKey(pa => pa.RequestingPartyId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<PoliticalParty>()
            .WithMany()
            .HasForeignKey(pa => pa.ReceivingPartyId)
            .OnDelete(DeleteBehavior.Restrict);
        #endregion
    }
}
