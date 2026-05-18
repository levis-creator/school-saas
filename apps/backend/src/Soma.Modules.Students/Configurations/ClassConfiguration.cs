using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Soma.Modules.Students.Entities;

namespace Soma.Modules.Students.Configurations;

public sealed class ClassConfiguration : IEntityTypeConfiguration<Class>
{
    public void Configure(EntityTypeBuilder<Class> b)
    {
        b.ToTable("classes");
        b.HasKey(x => x.Id);

        b.Property(x => x.SchoolId).IsRequired();
        b.HasIndex(x => x.SchoolId);

        b.Property(x => x.Name).HasMaxLength(100).IsRequired();
        b.HasIndex(x => new { x.SchoolId, x.AcademicYear, x.Name }).IsUnique();

        b.Property(x => x.Level).HasMaxLength(50).IsRequired();
        b.Property(x => x.AcademicYear).HasMaxLength(20).IsRequired();

        b.Property(x => x.Xmin).IsRowVersion();
    }
}
