using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Soma.Modules.Fees.Entities;

namespace Soma.Modules.Fees.Configurations;

public sealed class FeeStructureItemConfiguration : IEntityTypeConfiguration<FeeStructureItem>
{
    public void Configure(EntityTypeBuilder<FeeStructureItem> b)
    {
        b.ToTable("fee_structure_items");
        b.HasKey(x => x.Id);

        b.Property(x => x.SchoolId).IsRequired();
        b.HasIndex(x => x.SchoolId);

        b.Property(x => x.Name).HasMaxLength(200).IsRequired();
        b.Property(x => x.AmountKes).HasColumnType("numeric(12,2)").IsRequired();

        b.HasOne<FeeStructure>()
            .WithMany()
            .HasForeignKey(x => x.FeeStructureId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
