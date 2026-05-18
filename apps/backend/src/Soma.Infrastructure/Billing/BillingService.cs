using Microsoft.EntityFrameworkCore;
using Soma.Common.Abstractions;
using Soma.Common.Exceptions;
using Soma.Infrastructure.Persistence;
using Soma.Modules.Audit.Entities;
using Soma.Modules.Audit.Services;
using Soma.Modules.Billing.Dtos;
using Soma.Modules.Billing.Entities;
using Soma.Modules.Billing.Services;
using Soma.Modules.Identity.Entities;

namespace Soma.Infrastructure.Billing;

public sealed class BillingService : IBillingService
{
    private static readonly TimeSpan BillingPeriod = TimeSpan.FromDays(30);

    private readonly SomaDbContext _db;
    private readonly ICurrentSchool _currentSchool;
    private readonly IClock _clock;
    private readonly IAuditService _audit;

    public BillingService(SomaDbContext db, ICurrentSchool currentSchool, IClock clock, IAuditService audit)
    {
        _db = db;
        _currentSchool = currentSchool;
        _clock = clock;
        _audit = audit;
    }

    public async Task<SubscriptionStateDto> GetCurrentAsync(CancellationToken ct = default)
    {
        EnsureTenant();
        var (sub, tier) = await LoadCurrentAsync(ct);
        return ProjectState(sub, tier);
    }

    public async Task<SubscriptionStateDto> ChangeTierAsync(ChangeTierDto request, CancellationToken ct = default)
    {
        EnsureTenant();
        var (sub, oldTier) = await LoadCurrentAsync(ct);

        var newTier = await _db.SubscriptionTiers.IgnoreQueryFilters()
            .FirstOrDefaultAsync(t => t.Slug == request.TargetTierSlug && t.IsActive, ct)
            ?? throw new NotFoundException("tier_not_found",
                $"Subscription tier '{request.TargetTierSlug}' does not exist.");

        if (newTier.Id == sub.TierId)
        {
            return ProjectState(sub, oldTier);
        }

        sub.TierId = newTier.Id;
        // Upgrade vs downgrade: per §6 we don't pro-rate — the new tier takes
        // effect immediately and the next renewal invoice picks up the new price.
        await _db.SaveChangesAsync(ct);

        await _audit.LogAsync(
            entityType: nameof(SchoolSubscription),
            entityId: sub.Id.ToString(),
            action: AuditAction.BusinessEvent,
            code: newTier.MonthlyPriceKes > oldTier.MonthlyPriceKes
                ? "subscription.upgraded"
                : "subscription.downgraded",
            beforeJson: $"{{\"tier_slug\":\"{oldTier.Slug}\"}}",
            afterJson: $"{{\"tier_slug\":\"{newTier.Slug}\"}}",
            ct: ct);

        return ProjectState(sub, newTier);
    }

    public async Task<IReadOnlyList<BillingInvoiceDto>> ListInvoicesAsync(int page, int pageSize, CancellationToken ct = default)
    {
        EnsureTenant();
        var p = Math.Max(1, page);
        var s = Math.Clamp(pageSize, 1, 200);
        var rows = await _db.BillingInvoices
            .OrderByDescending(i => i.BillingPeriodStart)
            .Skip((p - 1) * s).Take(s)
            .ToListAsync(ct);
        return rows.Select(BillingInvoiceDto.From).ToList();
    }

    public async Task<BillingInvoiceDto> IssueRenewalInvoiceAsync(CancellationToken ct = default)
    {
        EnsureTenant();
        var (sub, tier) = await LoadCurrentAsync(ct);
        var schoolId = _currentSchool.Id;
        var now = _clock.UtcNow;

        var periodStart = DateOnly.FromDateTime(now.UtcDateTime);
        var periodEnd = periodStart.AddDays((int)BillingPeriod.TotalDays - 1);

        var alreadyIssued = await _db.BillingInvoices
            .AnyAsync(i => i.BillingPeriodStart == periodStart, ct);
        if (alreadyIssued)
        {
            throw new ConflictException("A renewal invoice for this period already exists.");
        }

        var invoice = new BillingInvoice
        {
            Id = Guid.CreateVersion7(),
            SchoolId = schoolId,
            SubscriptionId = sub.Id,
            TierSlug = tier.Slug,
            AmountKes = tier.MonthlyPriceKes,
            BillingPeriodStart = periodStart,
            BillingPeriodEnd = periodEnd,
            DueDate = periodStart.AddDays(7),
            Status = BillingInvoiceStatus.Open,
        };
        _db.BillingInvoices.Add(invoice);
        sub.CurrentPeriodEndsAt = now.AddDays(BillingPeriod.TotalDays);
        await _db.SaveChangesAsync(ct);

        await _audit.LogAsync(
            entityType: nameof(BillingInvoice),
            entityId: invoice.Id.ToString(),
            action: AuditAction.BusinessEvent,
            code: "billing.invoice_issued",
            ct: ct);

        return BillingInvoiceDto.From(invoice);
    }

    private async Task<(SchoolSubscription Sub, SubscriptionTier Tier)> LoadCurrentAsync(CancellationToken ct)
    {
        var schoolId = _currentSchool.Id;
        var sub = await _db.SchoolSubscriptions
            .Where(s => s.SchoolId == schoolId)
            .OrderByDescending(s => s.StartedAt)
            .FirstOrDefaultAsync(ct)
            ?? throw new NotFoundException("subscription_not_found", "No active subscription found.");

        var tier = await _db.SubscriptionTiers.IgnoreQueryFilters()
            .FirstAsync(t => t.Id == sub.TierId, ct);
        return (sub, tier);
    }

    private static SubscriptionStateDto ProjectState(SchoolSubscription sub, SubscriptionTier tier) => new(
        sub.Id, tier.Slug, tier.Name, tier.MonthlyPriceKes,
        sub.Status, sub.StartedAt, sub.CurrentPeriodEndsAt, tier.Features);

    private void EnsureTenant()
    {
        if (!_currentSchool.IsResolved)
        {
            throw new DomainException("no_tenant", "No school is in scope for this request.");
        }
    }
}
