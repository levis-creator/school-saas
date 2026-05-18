using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Soma.Modules.Identity.Entities;

namespace Soma.Modules.Identity.Configurations;

public sealed class PlatformUserPermissionOverrideConfiguration : IEntityTypeConfiguration<PlatformUserPermissionOverride>
{
    public void Configure(EntityTypeBuilder<PlatformUserPermissionOverride> b)
    {
        b.ToTable("platform_user_permission_overrides");
        b.HasKey(x => x.Id);

        b.Property(x => x.PermissionCode).HasMaxLength(100).IsRequired();
        b.Property(x => x.IsGrant).IsRequired();
        b.Property(x => x.CreatedAt).IsRequired();

        // One row per (user, code) — we use upsert semantics so flipping a
        // grant to a deny replaces the row rather than producing two.
        b.HasIndex(x => new { x.PlatformUserId, x.PermissionCode }).IsUnique();
        b.HasIndex(x => x.PlatformUserId);
    }
}
