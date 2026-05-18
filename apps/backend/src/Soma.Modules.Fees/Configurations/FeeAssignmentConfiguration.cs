using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Soma.Modules.Fees.Entities;

namespace Soma.Modules.Fees.Configurations;

public sealed class FeeAssignmentConfiguration : IEntityTypeConfiguration<FeeAssignment>
{
    public void Configure(EntityTypeBuilder<FeeAssignment> b)
    {
        b.ToTable("fee_assignments");
        b.HasKey(x => x.Id);

        b.Property(x => x.SchoolId).IsRequired();
        b.HasIndex(x => x.SchoolId);
        b.HasIndex(x => new { x.SchoolId, x.StudentId });

        b.Property(x => x.TotalKes).HasColumnType("numeric(12,2)").IsRequired();
        b.Property(x => x.PaidKes).HasColumnType("numeric(12,2)").IsRequired();
        b.Ignore(x => x.OutstandingKes); // computed in code, not stored

        b.Property(x => x.Status).HasConversion<string>().HasMaxLength(30).IsRequired();

        b.HasOne<FeeStructure>()
            .WithMany()
            .HasForeignKey(x => x.FeeStructureId)
            .OnDelete(DeleteBehavior.Restrict);

        b.Property(x => x.Xmin).IsRowVersion();
    }
}
