using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Soma.Modules.Platform.Entities;

namespace Soma.Modules.Platform.Configurations;

public sealed class FeatureOverrideConfiguration : IEntityTypeConfiguration<FeatureOverride>
{
    public void Configure(EntityTypeBuilder<FeatureOverride> b)
    {
        b.ToTable("feature_overrides");
        b.HasKey(x => x.Id);

        b.Property(x => x.FeatureCode).HasMaxLength(64).IsRequired();
        b.HasIndex(x => x.FeatureCode).IsUnique();

        b.Property(x => x.State)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        b.Property(x => x.MaintenanceMessage).HasMaxLength(500);

        b.Property(x => x.CreatedAt).IsRequired();
        b.Property(x => x.CreatedBy);
        b.Property(x => x.UpdatedAt);
        b.Property(x => x.UpdatedBy);

        b.Property(x => x.Xmin)
            .HasColumnName("xmin").HasColumnType("xid")
            .ValueGeneratedOnAddOrUpdate().IsConcurrencyToken();
    }
}
