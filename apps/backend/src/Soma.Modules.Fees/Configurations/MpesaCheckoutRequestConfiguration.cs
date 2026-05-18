using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Soma.Modules.Fees.Entities;

namespace Soma.Modules.Fees.Configurations;

public sealed class MpesaCheckoutRequestConfiguration : IEntityTypeConfiguration<MpesaCheckoutRequest>
{
    public void Configure(EntityTypeBuilder<MpesaCheckoutRequest> b)
    {
        b.ToTable("mpesa_checkout_requests");
        b.HasKey(x => x.Id);

        b.Property(x => x.SchoolId).IsRequired();
        b.HasIndex(x => x.SchoolId);

        b.Property(x => x.CheckoutRequestId).HasMaxLength(100).IsRequired();
        // UNIQUE per §11 — Daraja's CheckoutRequestID is our idempotency key.
        // Duplicate callbacks (Safaricom retries the POST several times) match
        // the same row and no-op rather than double-applying payments.
        b.HasIndex(x => x.CheckoutRequestId).IsUnique();

        b.Property(x => x.MerchantRequestId).HasMaxLength(100).IsRequired();
        b.Property(x => x.PhoneNumber).HasMaxLength(20).IsRequired();
        b.Property(x => x.AmountKes).HasColumnType("numeric(12,2)").IsRequired();
        b.Property(x => x.Status).HasConversion<string>().HasMaxLength(30).IsRequired();
        b.Property(x => x.ResultCode).HasMaxLength(10);
        b.Property(x => x.ResultDescription).HasMaxLength(500);
        b.Property(x => x.MpesaReceiptNumber).HasMaxLength(100);

        b.HasOne<FeeAssignment>()
            .WithMany()
            .HasForeignKey(x => x.FeeAssignmentId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
