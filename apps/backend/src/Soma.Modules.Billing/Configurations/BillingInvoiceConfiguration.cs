using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Soma.Modules.Billing.Entities;
using Soma.Modules.Identity.Entities;

namespace Soma.Modules.Billing.Configurations;

public sealed class BillingInvoiceConfiguration : IEntityTypeConfiguration<BillingInvoice>
{
    public void Configure(EntityTypeBuilder<BillingInvoice> b)
    {
        b.ToTable("billing_invoices");
        b.HasKey(x => x.Id);

        b.Property(x => x.SchoolId).IsRequired();
        b.HasIndex(x => x.SchoolId);
        b.HasIndex(x => new { x.SchoolId, x.Status });
        b.HasIndex(x => new { x.SchoolId, x.BillingPeriodStart }).IsUnique();

        b.Property(x => x.TierSlug).HasMaxLength(50).IsRequired();
        b.Property(x => x.AmountKes).HasColumnType("numeric(12,2)").IsRequired();
        b.Property(x => x.Status).HasConversion<string>().HasMaxLength(30).IsRequired();
        b.Property(x => x.MpesaReceiptNumber).HasMaxLength(100);

        b.HasOne<SchoolSubscription>()
            .WithMany()
            .HasForeignKey(x => x.SubscriptionId)
            .OnDelete(DeleteBehavior.Restrict);

        b.Property(x => x.Xmin).IsRowVersion();
    }
}
