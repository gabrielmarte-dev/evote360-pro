using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Persistence.EntityConfigurations;

public class AuditLogConfiguration : IEntityTypeConfiguration<AuditLog>
{
    public void Configure(EntityTypeBuilder<AuditLog> builder)
    {
        #region Basic Configuration

        builder.ToTable("AuditLogs");

        builder.HasKey(al => al.Id);

        #endregion

        #region Property Configuration

        builder.Property(al => al.Action)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(al => al.EntityName)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(al => al.EntityId)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(al => al.Description)
            .IsRequired()
            .HasMaxLength(1000);

        builder.Property(al => al.IpAddress)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(al => al.CreatedAt)
            .IsRequired();

        #endregion

        #region Relationships

        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(al => al.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        #endregion
    }
}