using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Soma.Modules.Identity.Entities;

namespace Soma.Modules.Identity.Configurations;

public sealed class SchoolConfiguration : IEntityTypeConfiguration<School>
{
    public void Configure(EntityTypeBuilder<School> b)
    {
        b.ToTable("schools");
        b.HasKey(x => x.Id);

        b.Property(x => x.Subdomain).HasMaxLength(63).IsRequired();
        b.HasIndex(x => x.Subdomain).IsUnique();

        b.Property(x => x.Name).HasMaxLength(200).IsRequired();
        b.Property(x => x.PrimaryColor).HasMaxLength(7);
        b.Property(x => x.LogoUrl).HasMaxLength(500);

        b.Property(x => x.Status).HasConversion<string>().HasMaxLength(30).IsRequired();

        b.Property(x => x.Xmin).IsRowVersion();
    }
}
