using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Soma.Modules.Audit.Entities;

namespace Soma.Modules.Audit.Configurations;

public sealed class AuditLogConfiguration : IEntityTypeConfiguration<AuditLog>
{
    public void Configure(EntityTypeBuilder<AuditLog> b)
    {
        b.ToTable("audit_logs");
        b.HasKey(x => x.Id);

        // school_id is nullable so platform-only events (e.g. platform-admin
        // login) can write without inventing a sentinel school. Indexes still
        // include SchoolId because almost every read filters on it; Postgres
        // B-tree indexes NULLs without issue.
        b.Property(x => x.SchoolId);
        b.HasIndex(x => x.SchoolId);
        b.HasIndex(x => new { x.SchoolId, x.CreatedAt });
        b.HasIndex(x => new { x.SchoolId, x.EntityType, x.EntityId });

        b.Property(x => x.Action).HasConversion<string>().HasMaxLength(30).IsRequired();
        b.Property(x => x.EntityType).HasMaxLength(100).IsRequired();
        b.Property(x => x.EntityId).HasMaxLength(100).IsRequired();
        b.Property(x => x.CorrelationId).HasMaxLength(100);
        b.Property(x => x.Code).HasMaxLength(100);

        b.Property(x => x.ActorEmail).HasMaxLength(320);
        b.Property(x => x.ActorRole).HasMaxLength(50);

        b.Property(x => x.BeforeJson).HasColumnType("jsonb");
        b.Property(x => x.AfterJson).HasColumnType("jsonb");
    }
}
