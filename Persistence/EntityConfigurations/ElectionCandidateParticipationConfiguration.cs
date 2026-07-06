using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Persistence.EntityConfigurations;

public class ElectionCandidateParticipationConfiguration : IEntityTypeConfiguration<ElectionCandidateParticipation>
{
    public void Configure(EntityTypeBuilder<ElectionCandidateParticipation> builder)
    {
        builder.ToTable("ElectionCandidateParticipations");
        builder.HasKey(x => x.Id);
        builder.HasIndex(x => new { x.ElectionId, x.CandidateId }).IsUnique();
        builder.HasOne<Election>().WithMany().HasForeignKey(x => x.ElectionId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Candidate>().WithMany().HasForeignKey(x => x.CandidateId).OnDelete(DeleteBehavior.Restrict);
    }
}
