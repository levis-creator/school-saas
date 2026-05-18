using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Soma.Modules.Communications.Entities;

namespace Soma.Modules.Communications.Configurations;

public sealed class SmsMessageConfiguration : IEntityTypeConfiguration<SmsMessage>
{
    public void Configure(EntityTypeBuilder<SmsMessage> b)
    {
        b.ToTable("sms_messages");
        b.HasKey(x => x.Id);

        b.Property(x => x.SchoolId).IsRequired();
        b.HasIndex(x => x.SchoolId);
        b.HasIndex(x => new { x.SchoolId, x.Status });

        b.Property(x => x.Recipient).HasMaxLength(20).IsRequired();
        b.Property(x => x.TemplateCode).HasMaxLength(100).IsRequired();
        b.Property(x => x.Body).HasMaxLength(1600).IsRequired();
        b.Property(x => x.Status).HasConversion<string>().HasMaxLength(30).IsRequired();
        b.Property(x => x.Provider).HasMaxLength(50).IsRequired();
        b.Property(x => x.ProviderMessageId).HasMaxLength(100);
        // Provider-message-id is the idempotency key for delivery-report callbacks.
        b.HasIndex(x => x.ProviderMessageId);
        b.Property(x => x.FailureReason).HasMaxLength(500);
    }
}
