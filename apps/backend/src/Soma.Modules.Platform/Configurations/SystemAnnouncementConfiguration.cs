using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Soma.Modules.Platform.Entities;

namespace Soma.Modules.Platform.Configurations;

public sealed class SystemAnnouncementConfiguration : IEntityTypeConfiguration<SystemAnnouncement>
{
    public void Configure(EntityTypeBuilder<SystemAnnouncement> b)
    {
        b.ToTable("system_announcements");
        b.HasKey(x => x.Id);

        b.Property(x => x.Severity)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        b.Property(x => x.Audience)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        b.Property(x => x.Message).HasMaxLength(500).IsRequired();

        b.Property(x => x.StartsAt).IsRequired();
        b.Property(x => x.EndsAt);
        b.Property(x => x.IsActive).IsRequired();

        b.Property(x => x.CreatedAt).IsRequired();
        b.Property(x => x.CreatedBy);
        b.Property(x => x.UpdatedAt);
        b.Property(x => x.UpdatedBy);

        b.Property(x => x.Xmin).HasColumnName("xmin").HasColumnType("xid").ValueGeneratedOnAddOrUpdate().IsConcurrencyToken();

        // Common query path: "give me currently-active announcements for audience X".
        // Index on (IsActive, Audience, StartsAt) keeps that fast even at 10k+ rows.
        b.HasIndex(x => new { x.IsActive, x.Audience, x.StartsAt });
    }
}
