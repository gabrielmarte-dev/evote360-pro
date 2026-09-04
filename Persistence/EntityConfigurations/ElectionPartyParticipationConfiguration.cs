using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Persistence.EntityConfigurations;

public class ElectionPartyParticipationConfiguration : IEntityTypeConfiguration<ElectionPartyParticipation>
{
    public void Configure(EntityTypeBuilder<ElectionPartyParticipation> builder)
    {
        builder.ToTable("ElectionPartyParticipations");
        builder.HasKey(x => x.Id);
        builder.HasIndex(x => new { x.ElectionId, x.PoliticalPartyId }).IsUnique();
        builder.HasOne<Election>().WithMany().HasForeignKey(x => x.ElectionId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<PoliticalParty>().WithMany().HasForeignKey(x => x.PoliticalPartyId).OnDelete(DeleteBehavior.Restrict);
    }
}
