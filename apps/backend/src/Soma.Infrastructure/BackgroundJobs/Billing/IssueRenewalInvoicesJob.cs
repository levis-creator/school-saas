using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Soma.Common.Abstractions;
using Soma.Infrastructure.Persistence;
using Soma.Modules.Audit.Entities;
using Soma.Modules.Audit.Services;
using Soma.Modules.Billing.Entities;
using Soma.Modules.Identity.Entities;

namespace Soma.Infrastructure.BackgroundJobs.Billing;

// Hangfire recurring job. Runs daily and does two things:
//   1. For any subscription whose period has ended, issue the next month's
//      invoice (Open, due in 5 days) and roll CurrentPeriodEndsAt forward.
//   2. For any Open invoice whose DueDate has passed, flip it Overdue and
//      flip the owning subscription Active → PastDue.
//
// Idempotency: BillingInvoiceConfiguration declares a unique index on
// (SchoolId, BillingPeriodStart), so a rerun on the same day is a no-op for
// any subscription whose invoice was already issued.
public sealed class IssueRenewalInvoicesJob
{
    public const string JobId = "billing.renewal";
    private const int InvoiceDueDays = 5;

    private readonly PlatformDbContext _db;
    private readonly IClock _clock;
    private readonly IPlatformAuditService _audit;
    private readonly ILogger<IssueRenewalInvoicesJob> _logger;

    public IssueRenewalInvoicesJob(
        PlatformDbContext db,
        IClock clock,
        IPlatformAuditService audit,
        ILogger<IssueRenewalInvoicesJob> logger)
    {
        _db = db;
        _clock = clock;
        _audit = audit;
        _logger = logger;
    }

    public async Task ExecuteAsync(CancellationToken ct = default)
    {
        var today = DateOnly.FromDateTime(_clock.UtcNow.UtcDateTime);
        var now = _clock.UtcNow;

        var renewal = await IssueRenewalsAsync(today, now, ct);
        var overdue = await MarkOverdueAsync(today, now, ct);

        _logger.LogInformation(
            "Billing renewal job complete: issued={Issued} marked_overdue={Overdue}",
            renewal.IssuedCount, overdue.MarkedCount);

        // One audit entry per run (not per invoice) — large fleets would otherwise
        // explode the audit table on first roll-over. Payload carries per-subscription
        // detail so finance can reconcile what the job touched without grepping logs.
        // Skip when nothing changed so a daily no-op run doesn't litter the log.
        if (renewal.IssuedCount > 0 || overdue.MarkedCount > 0)
        {
            var payload = JsonSerializer.Serialize(new
            {
                runDate = today.ToString("yyyy-MM-dd"),
                issued = new
                {
                    count = renewal.IssuedCount,
                    invoices = renewal.IssuedInvoices,
                },
                overdue = new
                {
                    count = overdue.MarkedCount,
                    invoices = overdue.OverdueInvoiceIds,
                    subscriptionsFlippedToPastDue = overdue.SubscriptionIdsFlipped,
                },
            });
            await _audit.LogAsync(
                entityType: "BillingRenewalJob",
                entityId: today.ToString("yyyy-MM-dd"),
                action: AuditAction.BusinessEvent,
                code: "billing.renewal.run",
                afterJson: payload,
                ct: ct);
        }
    }

    private readonly record struct RenewalSummary(
        int IssuedCount,
        IReadOnlyList<IssuedInvoiceLine> IssuedInvoices);

    private readonly record struct IssuedInvoiceLine(
        Guid InvoiceId,
        Guid SubscriptionId,
        Guid SchoolId,
        string TierSlug,
        decimal AmountKes,
        string BillingPeriodStart);

    private readonly record struct OverdueSummary(
        int MarkedCount,
        IReadOnlyList<Guid> OverdueInvoiceIds,
        IReadOnlyList<Guid> SubscriptionIdsFlipped);

    private async Task<RenewalSummary> IssueRenewalsAsync(DateOnly today, DateTimeOffset now, CancellationToken ct)
    {
        var due = await _db.SchoolSubscriptions
            .Where(s => (s.Status == SubscriptionStatus.Active
                         || s.Status == SubscriptionStatus.Trial
                         || s.Status == SubscriptionStatus.PastDue)
                        && s.CurrentPeriodEndsAt != null
                        && s.CurrentPeriodEndsAt <= now)
            .ToListAsync(ct);

        if (due.Count == 0)
        {
            return new RenewalSummary(0, Array.Empty<IssuedInvoiceLine>());
        }

        var tiers = await _db.SubscriptionTiers.ToDictionaryAsync(t => t.Id, ct);
        var issuedLines = new List<IssuedInvoiceLine>();

        foreach (var sub in due)
        {
            if (sub.CurrentPeriodEndsAt is not { } periodEndsAt)
            {
                continue;
            }
            if (!tiers.TryGetValue(sub.TierId, out var tier))
            {
                _logger.LogWarning(
                    "Subscription {SubscriptionId} references missing tier {TierId} — skipping renewal",
                    sub.Id, sub.TierId);
                continue;
            }

            var periodStart = DateOnly.FromDateTime(periodEndsAt.UtcDateTime);
            var periodEnd = periodStart.AddMonths(1);
            var dueDate = today.AddDays(InvoiceDueDays);

            var alreadyIssued = await _db.BillingInvoices
                .AnyAsync(i => i.SchoolId == sub.SchoolId && i.BillingPeriodStart == periodStart, ct);
            if (alreadyIssued)
            {
                continue;
            }

            var invoice = new BillingInvoice
            {
                Id = Guid.CreateVersion7(),
                SchoolId = sub.SchoolId,
                SubscriptionId = sub.Id,
                TierSlug = tier.Slug,
                AmountKes = tier.MonthlyPriceKes,
                BillingPeriodStart = periodStart,
                BillingPeriodEnd = periodEnd,
                DueDate = dueDate,
                Status = BillingInvoiceStatus.Open,
                CreatedAt = now,
            };
            _db.BillingInvoices.Add(invoice);

            sub.CurrentPeriodEndsAt = periodEndsAt.AddMonths(1);
            sub.UpdatedAt = now;
            issuedLines.Add(new IssuedInvoiceLine(
                InvoiceId: invoice.Id,
                SubscriptionId: sub.Id,
                SchoolId: sub.SchoolId,
                TierSlug: tier.Slug,
                AmountKes: tier.MonthlyPriceKes,
                BillingPeriodStart: periodStart.ToString("yyyy-MM-dd")));
        }

        await _db.SaveChangesAsync(ct);
        return new RenewalSummary(issuedLines.Count, issuedLines);
    }

    private async Task<OverdueSummary> MarkOverdueAsync(DateOnly today, DateTimeOffset now, CancellationToken ct)
    {
        var overdueInvoices = await _db.BillingInvoices
            .Where(i => i.Status == BillingInvoiceStatus.Open && i.DueDate < today)
            .ToListAsync(ct);

        if (overdueInvoices.Count == 0)
        {
            return new OverdueSummary(0, Array.Empty<Guid>(), Array.Empty<Guid>());
        }

        foreach (var invoice in overdueInvoices)
        {
            invoice.Status = BillingInvoiceStatus.Overdue;
            invoice.UpdatedAt = now;
        }

        var subscriptionIds = overdueInvoices.Select(i => i.SubscriptionId).Distinct().ToList();
        var subscriptions = await _db.SchoolSubscriptions
            .Where(s => subscriptionIds.Contains(s.Id) && s.Status == SubscriptionStatus.Active)
            .ToListAsync(ct);

        foreach (var sub in subscriptions)
        {
            sub.Status = SubscriptionStatus.PastDue;
            sub.UpdatedAt = now;
        }

        await _db.SaveChangesAsync(ct);
        return new OverdueSummary(
            MarkedCount: overdueInvoices.Count,
            OverdueInvoiceIds: overdueInvoices.Select(i => i.Id).ToList(),
            SubscriptionIdsFlipped: subscriptions.Select(s => s.Id).ToList());
    }
}
