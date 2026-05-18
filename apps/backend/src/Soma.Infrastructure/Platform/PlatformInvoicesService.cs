using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Soma.Common.Abstractions;
using Soma.Common.Dtos;
using Soma.Common.Exceptions;
using Soma.Infrastructure.Persistence;
using Soma.Modules.Audit.Entities;
using Soma.Modules.Audit.Services;
using Soma.Modules.Billing.Entities;
using Soma.Modules.Platform.Dtos;
using Soma.Modules.Platform.Services;

namespace Soma.Infrastructure.Platform;

// Reads + mutates BillingInvoice rows across all tenants via PlatformDbContext
// (BYPASSRLS). All write actions audit-log the operator and the supplied
// reason so finance can answer "why was this invoice marked paid manually?"
public sealed class PlatformInvoicesService : IPlatformInvoiceService
{
    private readonly PlatformDbContext _db;
    private readonly IClock _clock;
    private readonly IPlatformAuditService _audit;

    public PlatformInvoicesService(PlatformDbContext db, IClock clock, IPlatformAuditService audit)
    {
        _db = db;
        _clock = clock;
        _audit = audit;
    }

    public async Task<PaginatedResponse<PlatformInvoiceDto>> ListAsync(
        ListPlatformInvoicesQueryDto query,
        CancellationToken ct = default)
    {
        var page = Math.Max(1, query.Page);
        var pageSize = Math.Clamp(query.PageSize, 1, 200);

        var q = _db.BillingInvoices.AsQueryable();
        if (query.Status is not null)
        {
            q = q.Where(i => i.Status == query.Status.Value);
        }
        if (query.SchoolId is not null)
        {
            q = q.Where(i => i.SchoolId == query.SchoolId.Value);
        }
        if (query.From is not null)
        {
            q = q.Where(i => i.BillingPeriodStart >= query.From.Value);
        }
        if (query.To is not null)
        {
            q = q.Where(i => i.BillingPeriodStart <= query.To.Value);
        }

        var total = await q.LongCountAsync(ct);

        var rows = await q
            .OrderByDescending(i => i.CreatedAt)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .ToListAsync(ct);

        var items = await ProjectAsync(rows, ct);
        return new PaginatedResponse<PlatformInvoiceDto>(items, page, pageSize, total);
    }

    public async Task<IReadOnlyList<PlatformInvoiceDto>> ListForSchoolAsync(
        Guid schoolId,
        int limit,
        CancellationToken ct = default)
    {
        var safeLimit = Math.Clamp(limit, 1, 100);
        var rows = await _db.BillingInvoices
            .Where(i => i.SchoolId == schoolId)
            .OrderByDescending(i => i.BillingPeriodStart)
            .Take(safeLimit)
            .ToListAsync(ct);
        return await ProjectAsync(rows, ct);
    }

    public async Task<PlatformInvoiceDto> MarkPaidAsync(
        Guid id,
        MarkInvoicePaidDto request,
        CancellationToken ct = default)
    {
        var invoice = await _db.BillingInvoices.FirstOrDefaultAsync(i => i.Id == id, ct)
            ?? throw new NotFoundException("invoice_not_found", "Invoice not found.");

        // Idempotent: if already paid, surface as a no-op success so a clicked
        // button + a concurrent M-Pesa callback don't race to a hard error.
        if (invoice.Status == BillingInvoiceStatus.Paid)
        {
            return (await ProjectAsync([invoice], ct)).Single();
        }

        if (invoice.Status == BillingInvoiceStatus.Cancelled)
        {
            throw new DomainException(
                "invoice_voided",
                "Cannot mark a voided invoice as paid.");
        }

        var now = _clock.UtcNow;
        invoice.Status = BillingInvoiceStatus.Paid;
        invoice.PaidAt = now;
        invoice.MpesaReceiptNumber = request.Reference;
        invoice.UpdatedAt = now;
        await _db.SaveChangesAsync(ct);

        var payload = JsonSerializer.Serialize(new { note = request.Reason, reference = request.Reference });
        await _audit.LogAsync(
            entityType: "BillingInvoice",
            entityId: invoice.Id.ToString(),
            action: AuditAction.BusinessEvent,
            code: "platform.invoices.mark_paid",
            schoolId: invoice.SchoolId,
            afterJson: payload,
            ct: ct);

        return (await ProjectAsync([invoice], ct)).Single();
    }

    public async Task<PlatformInvoiceDto> VoidAsync(
        Guid id,
        VoidInvoiceDto request,
        CancellationToken ct = default)
    {
        var invoice = await _db.BillingInvoices.FirstOrDefaultAsync(i => i.Id == id, ct)
            ?? throw new NotFoundException("invoice_not_found", "Invoice not found.");

        if (invoice.Status == BillingInvoiceStatus.Paid)
        {
            throw new DomainException(
                "invoice_already_paid",
                "Cannot void an invoice that has already been paid.");
        }
        if (invoice.Status == BillingInvoiceStatus.Cancelled)
        {
            return (await ProjectAsync([invoice], ct)).Single();
        }

        var now = _clock.UtcNow;
        invoice.Status = BillingInvoiceStatus.Cancelled;
        invoice.UpdatedAt = now;
        await _db.SaveChangesAsync(ct);

        var payload = JsonSerializer.Serialize(new { note = request.Reason });
        await _audit.LogAsync(
            entityType: "BillingInvoice",
            entityId: invoice.Id.ToString(),
            action: AuditAction.BusinessEvent,
            code: "platform.invoices.void",
            schoolId: invoice.SchoolId,
            afterJson: payload,
            ct: ct);

        return (await ProjectAsync([invoice], ct)).Single();
    }

    private async Task<List<PlatformInvoiceDto>> ProjectAsync(
        IReadOnlyCollection<BillingInvoice> invoices,
        CancellationToken ct)
    {
        if (invoices.Count == 0)
        {
            return [];
        }
        var schoolIds = invoices.Select(i => i.SchoolId).Distinct().ToList();
        var schools = await _db.Schools
            .Where(s => schoolIds.Contains(s.Id))
            .Select(s => new { s.Id, s.Name, s.Subdomain })
            .ToDictionaryAsync(s => s.Id, ct);

        return invoices.Select(i =>
        {
            schools.TryGetValue(i.SchoolId, out var s);
            return new PlatformInvoiceDto(
                Id: i.Id,
                SchoolId: i.SchoolId,
                SchoolName: s?.Name ?? "(deleted)",
                SchoolSubdomain: s?.Subdomain ?? "—",
                SubscriptionId: i.SubscriptionId,
                TierSlug: i.TierSlug,
                AmountKes: i.AmountKes,
                BillingPeriodStart: i.BillingPeriodStart,
                BillingPeriodEnd: i.BillingPeriodEnd,
                DueDate: i.DueDate,
                Status: i.Status,
                PaidAt: i.PaidAt,
                MpesaReceiptNumber: i.MpesaReceiptNumber,
                CreatedAt: i.CreatedAt);
        }).ToList();
    }
}
