using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Persistence.EntityConfigurations;

public class AnonymousBallotConfiguration : IEntityTypeConfiguration<AnonymousBallot>
{
    public void Configure(EntityTypeBuilder<AnonymousBallot> builder)
    {
        #region Basic Configuration
        builder.ToTable("AnonymousBallots");

        builder.HasKey(ab => ab.Id);
        #endregion

        #region Property Configuration
        builder.Property(ab => ab.Id)
            .HasMaxLength(100);

        builder.Property(ab => ab.AnonymousTokenHash)
            .IsRequired()
            .HasMaxLength(256);

        builder.Property(ab => ab.Status)
            .IsRequired();

        builder.Property(ab => ab.CreatedAt)
            .IsRequired();
        #endregion

        #region Relationships
        builder.HasOne<Election>()
            .WithMany()
            .HasForeignKey(ab => ab.ElectionId)
            .OnDelete(DeleteBehavior.Restrict);
        #endregion
    }
}
