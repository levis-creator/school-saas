using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Soma.Modules.Identity.Entities;

namespace Soma.Modules.Identity.Configurations;

public sealed class PlatformRolePermissionConfiguration : IEntityTypeConfiguration<PlatformRolePermission>
{
    public void Configure(EntityTypeBuilder<PlatformRolePermission> b)
    {
        b.ToTable("platform_role_permissions");
        b.HasKey(x => new { x.RoleId, x.PermissionCode });

        b.Property(x => x.PermissionCode).HasMaxLength(100).IsRequired();
        b.Property(x => x.CreatedAt).IsRequired();

        b.HasIndex(x => x.RoleId);
    }
}
