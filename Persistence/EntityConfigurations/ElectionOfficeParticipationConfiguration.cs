using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Persistence.EntityConfigurations;

public class ElectionOfficeParticipationConfiguration : IEntityTypeConfiguration<ElectionOfficeParticipation>
{
    public void Configure(EntityTypeBuilder<ElectionOfficeParticipation> builder)
    {
        builder.ToTable("ElectionOfficeParticipations");
        builder.HasKey(x => x.Id);
        builder.HasIndex(x => new { x.ElectionId, x.ElectiveOfficeId }).IsUnique();
        builder.HasOne<Election>().WithMany().HasForeignKey(x => x.ElectionId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<ElectiveOffice>().WithMany().HasForeignKey(x => x.ElectiveOfficeId).OnDelete(DeleteBehavior.Restrict);
    }
}
