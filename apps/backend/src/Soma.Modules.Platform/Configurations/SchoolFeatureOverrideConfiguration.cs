using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Soma.Modules.Identity.Entities;
using Soma.Modules.Platform.Entities;

namespace Soma.Modules.Platform.Configurations;

public sealed class SchoolFeatureOverrideConfiguration : IEntityTypeConfiguration<SchoolFeatureOverride>
{
    public void Configure(EntityTypeBuilder<SchoolFeatureOverride> b)
    {
        b.ToTable("school_feature_overrides");
        b.HasKey(x => x.Id);

        b.Property(x => x.SchoolId).IsRequired();
        b.Property(x => x.FeatureCode).HasMaxLength(64).IsRequired();
        b.HasIndex(x => new { x.SchoolId, x.FeatureCode }).IsUnique();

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

        b.HasOne<School>().WithMany().HasForeignKey(x => x.SchoolId).OnDelete(DeleteBehavior.Cascade);
    }
}
