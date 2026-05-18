using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Soma.Modules.Fees.Entities;

namespace Soma.Modules.Fees.Configurations;

public sealed class FeeStructureConfiguration : IEntityTypeConfiguration<FeeStructure>
{
    public void Configure(EntityTypeBuilder<FeeStructure> b)
    {
        b.ToTable("fee_structures");
        b.HasKey(x => x.Id);

        b.Property(x => x.SchoolId).IsRequired();
        b.HasIndex(x => x.SchoolId);

        b.Property(x => x.Name).HasMaxLength(200).IsRequired();
        b.Property(x => x.AcademicYear).HasMaxLength(20).IsRequired();
        b.HasIndex(x => new { x.SchoolId, x.AcademicYear, x.Name }).IsUnique();

        b.Property(x => x.TotalKes).HasColumnType("numeric(12,2)").IsRequired();

        b.Property(x => x.Xmin).IsRowVersion();
    }
}
