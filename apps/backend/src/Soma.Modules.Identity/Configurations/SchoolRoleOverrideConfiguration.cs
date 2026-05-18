using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Soma.Modules.Identity.Entities;

namespace Soma.Modules.Identity.Configurations;

public sealed class SchoolRoleOverrideConfiguration : IEntityTypeConfiguration<SchoolRoleOverride>
{
    public void Configure(EntityTypeBuilder<SchoolRoleOverride> b)
    {
        b.ToTable("school_role_overrides");
        b.HasKey(x => x.Id);

        b.Property(x => x.SchoolId).IsRequired();
        b.HasIndex(x => new { x.SchoolId, x.RoleId, x.PermissionId }).IsUnique();

        b.HasOne<School>().WithMany().HasForeignKey(x => x.SchoolId).OnDelete(DeleteBehavior.Cascade);
        b.HasOne<Role>().WithMany().HasForeignKey(x => x.RoleId).OnDelete(DeleteBehavior.Cascade);
        b.HasOne<Permission>().WithMany().HasForeignKey(x => x.PermissionId).OnDelete(DeleteBehavior.Cascade);
    }
}
