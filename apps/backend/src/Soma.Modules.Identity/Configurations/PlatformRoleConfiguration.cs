using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Soma.Modules.Identity.Entities;

namespace Soma.Modules.Identity.Configurations;

public sealed class PlatformRoleConfiguration : IEntityTypeConfiguration<PlatformRole>
{
    public void Configure(EntityTypeBuilder<PlatformRole> b)
    {
        b.ToTable("platform_roles");
        b.HasKey(x => x.Id);

        b.Property(x => x.Slug).HasMaxLength(50).IsRequired();
        b.HasIndex(x => x.Slug).IsUnique();

        b.Property(x => x.Name).HasMaxLength(120).IsRequired();
        b.Property(x => x.Description).HasMaxLength(500);
        b.Property(x => x.IsSystem).IsRequired();
        b.Property(x => x.CreatedAt).IsRequired();
    }
}
