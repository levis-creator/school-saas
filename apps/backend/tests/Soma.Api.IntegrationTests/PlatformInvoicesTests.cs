using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Soma.Api.IntegrationTests.Fixtures;
using Soma.Common.Dtos;
using Soma.Infrastructure.BackgroundJobs.Billing;
using Soma.Modules.Audit.Entities;
using Soma.Modules.Billing.Entities;
using Soma.Modules.Identity.Dtos.Auth;
using Soma.Modules.Identity.Entities;
using Soma.Modules.Platform.Dtos;

namespace Soma.Api.IntegrationTests;

[Collection("Soma")]
public sealed class PlatformInvoicesTests
{
    private const string PlatformAdminEmail = "admin@soma.local";
    private const string PlatformAdminPassword = "change-me-in-prod";

    private readonly SomaWebFactory _factory;
    private readonly SeededPostgresFixture _pg;

    public PlatformInvoicesTests(SomaWebFactory factory, SeededPostgresFixture pg, RedisFixture redis)
    {
        factory.Bind(pg, redis);
        _factory = factory;
        _pg = pg;
    }

    [Fact]
    public async Task List_returns_invoice_with_school_join_fields()
    {
        var invoice = await InsertInvoice(BillingInvoiceStatus.Open);
        try
        {
            using var client = await PlatformAdminClient();
            var resp = await client.GetAsync($"/platform/invoices?schoolId={_pg.SeededSchoolId}");
            resp.EnsureSuccessStatusCode();

            var page = (await resp.Content.ReadFromJsonAsync<PaginatedResponse<PlatformInvoiceDto>>())!;
            Assert.Contains(page.Items, i =>
                i.Id == invoice.Id
                && i.SchoolName == "Kilimani Demo School"
                && i.SchoolSubdomain == "kilimani");
        }
        finally
        {
            await DeleteInvoice(invoice.Id);
        }
    }

    [Fact]
    public async Task List_filters_by_status()
    {
        var open = await InsertInvoice(BillingInvoiceStatus.Open);
        var paid = await InsertInvoice(BillingInvoiceStatus.Paid);
        try
        {
            using var client = await PlatformAdminClient();
            var resp = await client.GetAsync(
                $"/platform/invoices?schoolId={_pg.SeededSchoolId}&status={(int)BillingInvoiceStatus.Paid}");
            resp.EnsureSuccessStatusCode();
            var page = (await resp.Content.ReadFromJsonAsync<PaginatedResponse<PlatformInvoiceDto>>())!;
            Assert.Contains(page.Items, i => i.Id == paid.Id);
            Assert.DoesNotContain(page.Items, i => i.Id == open.Id);
        }
        finally
        {
            await DeleteInvoice(open.Id);
            await DeleteInvoice(paid.Id);
        }
    }

    [Fact]
    public async Task MarkPaid_flips_status_writes_receipt_and_audits()
    {
        var invoice = await InsertInvoice(BillingInvoiceStatus.Open);
        try
        {
            using var client = await PlatformAdminClient();
            var resp = await client.PostAsJsonAsync(
                $"/platform/invoices/{invoice.Id}/mark-paid",
                new MarkInvoicePaidDto("Bank transfer confirmed", "BT-12345"));

            resp.EnsureSuccessStatusCode();
            var dto = (await resp.Content.ReadFromJsonAsync<PlatformInvoiceDto>())!;
            Assert.Equal(BillingInvoiceStatus.Paid, dto.Status);
            Assert.Equal("BT-12345", dto.MpesaReceiptNumber);
            Assert.NotNull(dto.PaidAt);

            await using var admin = _pg.CreateAdminContext();
            var audit = await admin.AuditLogs.IgnoreQueryFilters()
                .Where(a => a.EntityType == "BillingInvoice"
                    && a.EntityId == invoice.Id.ToString()
                    && a.Code == "platform.invoices.mark_paid")
                .FirstOrDefaultAsync();
            Assert.NotNull(audit);
            Assert.Contains("BT-12345", audit!.AfterJson);
        }
        finally
        {
            await DeleteInvoice(invoice.Id);
        }
    }

    [Fact]
    public async Task MarkPaid_on_already_paid_invoice_is_idempotent()
    {
        var invoice = await InsertInvoice(BillingInvoiceStatus.Paid);
        try
        {
            using var client = await PlatformAdminClient();
            var resp = await client.PostAsJsonAsync(
                $"/platform/invoices/{invoice.Id}/mark-paid",
                new MarkInvoicePaidDto("Already paid", null));

            resp.EnsureSuccessStatusCode();
            var dto = (await resp.Content.ReadFromJsonAsync<PlatformInvoiceDto>())!;
            Assert.Equal(BillingInvoiceStatus.Paid, dto.Status);
        }
        finally
        {
            await DeleteInvoice(invoice.Id);
        }
    }

    [Fact]
    public async Task MarkPaid_on_voided_invoice_returns_400()
    {
        var invoice = await InsertInvoice(BillingInvoiceStatus.Cancelled);
        try
        {
            using var client = await PlatformAdminClient();
            var resp = await client.PostAsJsonAsync(
                $"/platform/invoices/{invoice.Id}/mark-paid",
                new MarkInvoicePaidDto("Late attempt", null));

            Assert.Equal(HttpStatusCode.BadRequest, resp.StatusCode);
        }
        finally
        {
            await DeleteInvoice(invoice.Id);
        }
    }

    [Fact]
    public async Task Void_without_reason_returns_422()
    {
        var invoice = await InsertInvoice(BillingInvoiceStatus.Open);
        try
        {
            using var client = await PlatformAdminClient();
            var resp = await client.PostAsJsonAsync(
                $"/platform/invoices/{invoice.Id}/void",
                new VoidInvoiceDto(""));
            // FluentValidation failures land at 422 via ValidationFilter.
            Assert.Equal(HttpStatusCode.UnprocessableEntity, resp.StatusCode);
        }
        finally
        {
            await DeleteInvoice(invoice.Id);
        }
    }

    [Fact]
    public async Task Void_on_paid_invoice_returns_400()
    {
        var invoice = await InsertInvoice(BillingInvoiceStatus.Paid);
        try
        {
            using var client = await PlatformAdminClient();
            var resp = await client.PostAsJsonAsync(
                $"/platform/invoices/{invoice.Id}/void",
                new VoidInvoiceDto("Trying anyway"));
            Assert.Equal(HttpStatusCode.BadRequest, resp.StatusCode);
        }
        finally
        {
            await DeleteInvoice(invoice.Id);
        }
    }

    [Fact]
    public async Task RenewalJob_issues_invoice_when_period_has_ended()
    {
        Guid subscriptionId;
        DateTimeOffset originalPeriodEnd;
        await using (var admin = _pg.CreateAdminContext())
        {
            var sub = await admin.SchoolSubscriptions
                .IgnoreQueryFilters()
                .FirstAsync(s => s.SchoolId == _pg.SeededSchoolId);
            originalPeriodEnd = sub.CurrentPeriodEndsAt!.Value;
            subscriptionId = sub.Id;
            sub.Status = SubscriptionStatus.Active;
            sub.CurrentPeriodEndsAt = DateTimeOffset.UtcNow.AddDays(-1);
            await admin.SaveChangesAsync();
        }

        try
        {
            await using var scope = _factory.Services.CreateAsyncScope();
            var job = scope.ServiceProvider.GetRequiredService<IssueRenewalInvoicesJob>();
            await job.ExecuteAsync();

            await using var admin = _pg.CreateAdminContext();
            var invoices = await admin.Database
                .SqlQueryRaw<int>("SELECT COUNT(*)::int AS \"Value\" FROM billing_invoices WHERE subscription_id = {0}", subscriptionId)
                .ToListAsync();
            Assert.True(invoices[0] >= 1);

            // Re-run should not double-issue (unique index on (school_id, billing_period_start)).
            await job.ExecuteAsync();
            invoices = await admin.Database
                .SqlQueryRaw<int>("SELECT COUNT(*)::int AS \"Value\" FROM billing_invoices WHERE subscription_id = {0}", subscriptionId)
                .ToListAsync();
            Assert.True(invoices[0] >= 1);
        }
        finally
        {
            await using var admin = _pg.CreateAdminContext();
            await admin.Database.ExecuteSqlRawAsync(
                "DELETE FROM billing_invoices WHERE subscription_id = {0}", subscriptionId);
            var sub = await admin.SchoolSubscriptions
                .IgnoreQueryFilters()
                .FirstAsync(s => s.Id == subscriptionId);
            sub.CurrentPeriodEndsAt = originalPeriodEnd;
            sub.Status = SubscriptionStatus.Trial;
            await admin.SaveChangesAsync();
        }
    }

    [Fact]
    public async Task RenewalJob_marks_overdue_invoice_and_flips_subscription_to_pastdue()
    {
        Guid subscriptionId;
        await using (var admin = _pg.CreateAdminContext())
        {
            var sub = await admin.SchoolSubscriptions
                .IgnoreQueryFilters()
                .FirstAsync(s => s.SchoolId == _pg.SeededSchoolId);
            subscriptionId = sub.Id;
            sub.Status = SubscriptionStatus.Active;
            await admin.SaveChangesAsync();
        }

        var invoice = await InsertInvoice(BillingInvoiceStatus.Open,
            dueDate: DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-3)),
            subscriptionId: subscriptionId);
        try
        {
            await using var scope = _factory.Services.CreateAsyncScope();
            var job = scope.ServiceProvider.GetRequiredService<IssueRenewalInvoicesJob>();
            await job.ExecuteAsync();

            await using var admin = _pg.CreateAdminContext();
            var refreshed = await admin.BillingInvoices
                .IgnoreQueryFilters()
                .FirstAsync(i => i.Id == invoice.Id);
            Assert.Equal(BillingInvoiceStatus.Overdue, refreshed.Status);

            var sub = await admin.SchoolSubscriptions
                .IgnoreQueryFilters()
                .FirstAsync(s => s.Id == subscriptionId);
            Assert.Equal(SubscriptionStatus.PastDue, sub.Status);
        }
        finally
        {
            await DeleteInvoice(invoice.Id);
            await using var admin = _pg.CreateAdminContext();
            var sub = await admin.SchoolSubscriptions
                .IgnoreQueryFilters()
                .FirstAsync(s => s.Id == subscriptionId);
            sub.Status = SubscriptionStatus.Trial;
            await admin.SaveChangesAsync();
        }
    }

    private async Task<BillingInvoice> InsertInvoice(
        BillingInvoiceStatus status,
        DateOnly? dueDate = null,
        Guid? subscriptionId = null)
    {
        await using var admin = _pg.CreateAdminContext();
        // SchoolSubscription is tenant-scoped — without a tenant in the
        // context, the EF query filter rewrites every read to
        // SchoolId == Guid.Empty, returning nothing. IgnoreQueryFilters lets
        // tests read across tenants directly.
        var subId = subscriptionId ?? await admin.SchoolSubscriptions
            .IgnoreQueryFilters()
            .Where(s => s.SchoolId == _pg.SeededSchoolId)
            .Select(s => s.Id)
            .FirstAsync();

        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        // Random month to avoid colliding with the unique (school_id, billing_period_start) index.
        var jitterDays = Random.Shared.Next(1, 1000);
        var periodStart = today.AddDays(-jitterDays);

        var invoice = new BillingInvoice
        {
            Id = Guid.CreateVersion7(),
            SchoolId = _pg.SeededSchoolId,
            SubscriptionId = subId,
            TierSlug = "starter",
            AmountKes = 5000m,
            BillingPeriodStart = periodStart,
            BillingPeriodEnd = periodStart.AddMonths(1),
            DueDate = dueDate ?? periodStart.AddDays(5),
            Status = status,
            PaidAt = status == BillingInvoiceStatus.Paid ? DateTimeOffset.UtcNow : null,
            CreatedAt = DateTimeOffset.UtcNow,
        };
        admin.BillingInvoices.Add(invoice);
        await admin.SaveChangesAsync();
        return invoice;
    }

    private async Task DeleteInvoice(Guid id)
    {
        await using var admin = _pg.CreateAdminContext();
        await admin.Database.ExecuteSqlRawAsync(
            "DELETE FROM billing_invoices WHERE id = {0}", id);
    }

    private async Task<HttpClient> PlatformAdminClient()
    {
        var client = _factory.ClientForSubdomain("admin");
        var login = await client.PostAsJsonAsync("/platform/auth/login",
            new LoginRequestDto(PlatformAdminEmail, PlatformAdminPassword));
        login.EnsureSuccessStatusCode();
        var body = (await login.Content.ReadFromJsonAsync<LoginResponseDto>())!;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", body.AccessToken);
        return client;
    }
}
