using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Soma.Common.Abstractions;
using Soma.Common.Exceptions;
using Soma.Infrastructure.Persistence;
using Soma.Modules.Audit.Entities;
using Soma.Modules.Audit.Services;
using Soma.Modules.Billing.Entities;
using Soma.Modules.Identity.Entities;
using Soma.Modules.Platform.Dtos;
using Soma.Modules.Platform.Services;

namespace Soma.Infrastructure.Platform;

// Cross-tenant SchoolSubscription admin. Runs against PlatformDbContext so it
// can see every tenant's row (BYPASSRLS) — same pattern as PlatformSchoolsService.
public sealed class PlatformSubscriptionsService : IPlatformSubscriptionsService
{
    private static readonly BillingInvoiceStatus[] OpenInvoiceStatuses =
    [
        BillingInvoiceStatus.Open,
        BillingInvoiceStatus.Overdue,
    ];

    private readonly PlatformDbContext _db;
    private readonly IClock _clock;
    private readonly IPlatformInvoiceService _invoices;
    private readonly IPlatformAuditService _audit;

    public PlatformSubscriptionsService(
        PlatformDbContext db,
        IClock clock,
        IPlatformInvoiceService invoices,
        IPlatformAuditService audit)
    {
        _db = db;
        _clock = clock;
        _invoices = invoices;
        _audit = audit;
    }

    public async Task<IReadOnlyList<PlatformSubscriptionDto>> ListAsync(
        int page,
        int pageSize,
        Guid? schoolId,
        SubscriptionStatus? status,
        CancellationToken ct = default)
    {
        var p = Math.Max(1, page);
        var s = Math.Clamp(pageSize, 1, 200);

        var query = _db.SchoolSubscriptions.AsQueryable();
        if (schoolId is not null)
        {
            query = query.Where(x => x.SchoolId == schoolId.Value);
        }
        if (status is not null)
        {
            query = query.Where(x => x.Status == status.Value);
        }

        var rows = await query
            .OrderByDescending(x => x.StartedAt)
            .Skip((p - 1) * s).Take(s)
            .ToListAsync(ct);

        return await ProjectAsync(rows, ct);
    }

    public async Task<PlatformSubscriptionDto?> GetAsync(Guid id, CancellationToken ct = default)
    {
        var row = await _db.SchoolSubscriptions.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (row is null)
        {
            return null;
        }
        var dtos = await ProjectAsync([row], ct);
        return dtos.SingleOrDefault();
    }

    public async Task<PlatformSchoolSubscriptionDto?> GetForSchoolAsync(
        Guid schoolId,
        CancellationToken ct = default)
    {
        // Most-recent non-cancelled subscription; if none, fall back to the
        // most recent cancelled one so the tab can still show history.
        var sub = await _db.SchoolSubscriptions
            .Where(s => s.SchoolId == schoolId)
            .OrderBy(s => s.Status == SubscriptionStatus.Cancelled ? 1 : 0)
            .ThenByDescending(s => s.StartedAt)
            .FirstOrDefaultAsync(ct);

        if (sub is null)
        {
            return null;
        }

        var dtos = await ProjectAsync([sub], ct);
        var recentInvoices = await _invoices.ListForSchoolAsync(schoolId, 12, ct);
        return new PlatformSchoolSubscriptionDto(dtos.Single(), recentInvoices);
    }

    public async Task<IReadOnlyList<SubscriptionTierDto>> ListTiersAsync(CancellationToken ct = default)
    {
        var rows = await _db.SubscriptionTiers
            .OrderBy(t => t.SortOrder)
            .ThenBy(t => t.Name)
            .ToListAsync(ct);

        return rows
            .Select(t => new SubscriptionTierDto(t.Id, t.Slug, t.Name, t.MonthlyPriceKes, t.Features, t.IsActive, t.MaxStudents, t.MaxStaff))
            .ToList();
    }

    public async Task<PlatformSubscriptionDto> CreateAsync(
        CreateSubscriptionDto request,
        CancellationToken ct = default)
    {
        var school = await _db.Schools.FirstOrDefaultAsync(x => x.Id == request.SchoolId, ct)
            ?? throw new NotFoundException("school_not_found", "School not found.");

        var tier = await _db.SubscriptionTiers.FirstOrDefaultAsync(x => x.Slug == request.TierSlug, ct)
            ?? throw new NotFoundException("tier_not_found", $"Subscription tier '{request.TierSlug}' was not found.");

        if (!tier.IsActive)
        {
            throw new DomainException("tier_inactive",
                $"Subscription tier '{tier.Slug}' is no longer available for new subscriptions.");
        }

        // Conflict guard: one live subscription per school. Cancelled rows are
        // historical and don't block a new assignment.
        var liveExists = await _db.SchoolSubscriptions
            .AnyAsync(x => x.SchoolId == request.SchoolId && x.Status != SubscriptionStatus.Cancelled, ct);
        if (liveExists)
        {
            throw new ConflictException(
                $"School '{school.Subdomain}' already has an active subscription. Change its tier instead.");
        }

        var now = _clock.UtcNow;
        var entity = new SchoolSubscription
        {
            Id = Guid.CreateVersion7(),
            SchoolId = request.SchoolId,
            TierId = tier.Id,
            Status = request.Status,
            StartedAt = now,
            CurrentPeriodEndsAt = request.PeriodDays is int days ? now.AddDays(days) : null,
            CreatedAt = now,
        };

        _db.SchoolSubscriptions.Add(entity);
        await _db.SaveChangesAsync(ct);

        await _audit.LogAsync(
            entityType: nameof(SchoolSubscription),
            entityId: entity.Id.ToString(),
            action: AuditAction.BusinessEvent,
            code: "platform.subscriptions.create",
            schoolId: entity.SchoolId,
            afterJson: JsonSerializer.Serialize(new
            {
                schoolId = entity.SchoolId,
                tierSlug = tier.Slug,
                status = entity.Status.ToString(),
                periodDays = request.PeriodDays
            }),
            ct: ct);

        return ToDto(entity, school.Subdomain, school.Name, tier, openInvoicesCount: 0);
    }

    public async Task<PlatformSubscriptionDto> ChangeTierAsync(
        Guid id,
        ChangeSubscriptionTierDto request,
        CancellationToken ct = default)
    {
        var (sub, school) = await LoadOrThrowAsync(id, ct);

        var tier = await _db.SubscriptionTiers.FirstOrDefaultAsync(x => x.Slug == request.TierSlug, ct)
            ?? throw new NotFoundException("tier_not_found", $"Subscription tier '{request.TierSlug}' was not found.");

        if (!tier.IsActive)
        {
            throw new DomainException("tier_inactive",
                $"Subscription tier '{tier.Slug}' is no longer available.");
        }

        // No-op guard: keeps the audit log free of empty change rows.
        if (sub.TierId == tier.Id)
        {
            var dtos = await ProjectAsync([sub], ct);
            return dtos.Single();
        }

        var previousTierId = sub.TierId;
        sub.TierId = tier.Id;
        sub.UpdatedAt = _clock.UtcNow;
        await _db.SaveChangesAsync(ct);

        await _audit.LogAsync(
            entityType: nameof(SchoolSubscription),
            entityId: sub.Id.ToString(),
            action: AuditAction.BusinessEvent,
            code: "platform.subscriptions.change_tier",
            schoolId: sub.SchoolId,
            beforeJson: JsonSerializer.Serialize(new { tierId = previousTierId }),
            afterJson: JsonSerializer.Serialize(new { tierId = tier.Id, tierSlug = tier.Slug }),
            ct: ct);

        var changed = await ProjectAsync([sub], ct);
        return changed.Single();
    }

    public async Task SuspendAsync(Guid id, SuspendSubscriptionDto request, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(request.Reason))
        {
            throw new DomainException("missing_reason", "A reason is required to suspend a subscription.");
        }

        var (sub, _) = await LoadOrThrowAsync(id, ct);
        if (sub.Status == SubscriptionStatus.Cancelled)
        {
            throw new DomainException("invalid_transition", "A cancelled subscription cannot be suspended.");
        }

        sub.Status = SubscriptionStatus.Suspended;
        sub.UpdatedAt = _clock.UtcNow;
        await _db.SaveChangesAsync(ct);

        await _audit.LogAsync(
            entityType: nameof(SchoolSubscription),
            entityId: sub.Id.ToString(),
            action: AuditAction.BusinessEvent,
            code: "platform.subscriptions.suspend",
            schoolId: sub.SchoolId,
            afterJson: JsonSerializer.Serialize(new { reason = request.Reason }),
            ct: ct);
    }

    public async Task ReactivateAsync(Guid id, CancellationToken ct = default)
    {
        var (sub, _) = await LoadOrThrowAsync(id, ct);
        if (sub.Status == SubscriptionStatus.Cancelled)
        {
            throw new DomainException("invalid_transition",
                "A cancelled subscription cannot be reactivated — create a new one.");
        }

        sub.Status = SubscriptionStatus.Active;
        sub.UpdatedAt = _clock.UtcNow;
        await _db.SaveChangesAsync(ct);

        await _audit.LogAsync(
            entityType: nameof(SchoolSubscription),
            entityId: sub.Id.ToString(),
            action: AuditAction.BusinessEvent,
            code: "platform.subscriptions.reactivate",
            schoolId: sub.SchoolId,
            ct: ct);
    }

    public async Task CancelAsync(Guid id, CancelSubscriptionDto request, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(request.Reason))
        {
            throw new DomainException("missing_reason", "A reason is required to cancel a subscription.");
        }

        var (sub, _) = await LoadOrThrowAsync(id, ct);
        if (sub.Status == SubscriptionStatus.Cancelled)
        {
            return; // idempotent
        }

        var now = _clock.UtcNow;
        sub.Status = SubscriptionStatus.Cancelled;
        sub.CancelledAt = now;
        sub.UpdatedAt = now;
        await _db.SaveChangesAsync(ct);

        await _audit.LogAsync(
            entityType: nameof(SchoolSubscription),
            entityId: sub.Id.ToString(),
            action: AuditAction.BusinessEvent,
            code: "platform.subscriptions.cancel",
            schoolId: sub.SchoolId,
            afterJson: JsonSerializer.Serialize(new { reason = request.Reason }),
            ct: ct);
    }

    private async Task<(SchoolSubscription Sub, School School)> LoadOrThrowAsync(Guid id, CancellationToken ct)
    {
        var sub = await _db.SchoolSubscriptions.FirstOrDefaultAsync(x => x.Id == id, ct)
            ?? throw new NotFoundException("subscription_not_found", "Subscription not found.");
        var school = await _db.Schools.FirstOrDefaultAsync(x => x.Id == sub.SchoolId, ct)
            ?? throw new NotFoundException("school_not_found", "School not found.");
        return (sub, school);
    }

    private async Task<List<PlatformSubscriptionDto>> ProjectAsync(
        IReadOnlyCollection<SchoolSubscription> subs,
        CancellationToken ct)
    {
        if (subs.Count == 0)
        {
            return [];
        }

        var schoolIds = subs.Select(x => x.SchoolId).Distinct().ToList();
        var tierIds = subs.Select(x => x.TierId).Distinct().ToList();
        var subscriptionIds = subs.Select(x => x.Id).Distinct().ToList();

        var schools = await _db.Schools
            .Where(s => schoolIds.Contains(s.Id))
            .ToDictionaryAsync(s => s.Id, ct);
        var tiers = await _db.SubscriptionTiers
            .Where(t => tierIds.Contains(t.Id))
            .ToDictionaryAsync(t => t.Id, ct);
        // One round trip for all subscriptions in the page — avoids N+1.
        var openInvoiceCounts = await _db.BillingInvoices
            .Where(i => subscriptionIds.Contains(i.SubscriptionId)
                && OpenInvoiceStatuses.Contains(i.Status))
            .GroupBy(i => i.SubscriptionId)
            .Select(g => new { SubscriptionId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.SubscriptionId, x => x.Count, ct);

        return subs.Select(sub =>
        {
            schools.TryGetValue(sub.SchoolId, out var school);
            tiers.TryGetValue(sub.TierId, out var tier);
            openInvoiceCounts.TryGetValue(sub.Id, out var openCount);
            return ToDto(sub, school?.Subdomain ?? "(missing)", school?.Name ?? "(missing)", tier, openCount);
        }).ToList();
    }

    private static PlatformSubscriptionDto ToDto(
        SchoolSubscription sub,
        string schoolSubdomain,
        string schoolName,
        SubscriptionTier? tier,
        int openInvoicesCount) =>
        new(
            Id: sub.Id,
            SchoolId: sub.SchoolId,
            SchoolSubdomain: schoolSubdomain,
            SchoolName: schoolName,
            TierSlug: tier?.Slug ?? "(missing)",
            TierName: tier?.Name ?? "(missing)",
            MonthlyPriceKes: tier?.MonthlyPriceKes ?? 0m,
            Status: sub.Status,
            StartedAt: sub.StartedAt,
            CurrentPeriodEndsAt: sub.CurrentPeriodEndsAt,
            CancelledAt: sub.CancelledAt,
            OpenInvoicesCount: openInvoicesCount);
}
