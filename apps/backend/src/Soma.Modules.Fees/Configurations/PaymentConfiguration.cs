using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Soma.Modules.Fees.Entities;

namespace Soma.Modules.Fees.Configurations;

public sealed class PaymentConfiguration : IEntityTypeConfiguration<Payment>
{
    public void Configure(EntityTypeBuilder<Payment> b)
    {
        b.ToTable("payments");
        b.HasKey(x => x.Id);

        b.Property(x => x.SchoolId).IsRequired();
        b.HasIndex(x => x.SchoolId);
        b.HasIndex(x => new { x.SchoolId, x.FeeAssignmentId });

        b.Property(x => x.AmountKes).HasColumnType("numeric(12,2)").IsRequired();
        b.Property(x => x.Channel).HasConversion<string>().HasMaxLength(30).IsRequired();
        b.Property(x => x.ExternalReference).HasMaxLength(100);
        b.Property(x => x.Notes).HasMaxLength(1000);

        b.HasOne<FeeAssignment>()
            .WithMany()
            .HasForeignKey(x => x.FeeAssignmentId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
