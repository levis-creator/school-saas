using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Soma.Modules.Identity.Entities;

namespace Soma.Modules.Identity.Configurations;

public sealed class SubscriptionTierConfiguration : IEntityTypeConfiguration<SubscriptionTier>
{
    public void Configure(EntityTypeBuilder<SubscriptionTier> b)
    {
        b.ToTable("subscription_tiers");
        b.HasKey(x => x.Id);

        b.Property(x => x.Slug).HasMaxLength(50).IsRequired();
        b.HasIndex(x => x.Slug).IsUnique();

        b.Property(x => x.Name).HasMaxLength(120).IsRequired();

        b.Property(x => x.MonthlyPriceKes)
            .HasColumnType("numeric(12,2)")
            .IsRequired();

        b.Property(x => x.Features)
            .HasColumnType("jsonb")
            .HasConversion(
                v => System.Text.Json.JsonSerializer.Serialize(v, (System.Text.Json.JsonSerializerOptions?)null),
                v => System.Text.Json.JsonSerializer.Deserialize<List<string>>(v, (System.Text.Json.JsonSerializerOptions?)null) ?? new List<string>(),
                new Microsoft.EntityFrameworkCore.ChangeTracking.ValueComparer<IReadOnlyList<string>>(
                    (a, b) => (a == null && b == null) || (a != null && b != null && a.SequenceEqual(b)),
                    v => v == null ? 0 : v.Aggregate(0, (h, s) => HashCode.Combine(h, s.GetHashCode())),
                    v => v.ToList()))
            .IsRequired();

        b.Property(x => x.SortOrder).IsRequired();
        b.Property(x => x.IsActive).IsRequired();

        // Both default to NULL (= unlimited) so the column add migration is safe
        // on existing rows. Seeder backfills the standard catalog explicitly.
        b.Property(x => x.MaxStudents);
        b.Property(x => x.MaxStaff);
    }
}
