using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Soma.Api.IntegrationTests.Fixtures;
using Soma.Modules.Billing.Entities;
using Soma.Modules.Identity.Dtos.Auth;
using Soma.Modules.Platform.Dtos;

namespace Soma.Api.IntegrationTests;

[Collection("Soma")]
public sealed class PlatformSchoolSubscriptionEndpointTests
{
    private const string PlatformAdminEmail = "admin@soma.local";
    private const string PlatformAdminPassword = "change-me-in-prod";

    private readonly SomaWebFactory _factory;
    private readonly SeededPostgresFixture _pg;

    public PlatformSchoolSubscriptionEndpointTests(SomaWebFactory factory, SeededPostgresFixture pg, RedisFixture redis)
    {
        factory.Bind(pg, redis);
        _factory = factory;
        _pg = pg;
    }

    [Fact]
    public async Task GetForSchool_returns_subscription_with_open_invoice_count_and_recent_invoices()
    {
        var open = await InsertInvoice(BillingInvoiceStatus.Open);
        var overdue = await InsertInvoice(BillingInvoiceStatus.Overdue);
        var paid = await InsertInvoice(BillingInvoiceStatus.Paid);

        try
        {
            using var client = await PlatformAdminClient();
            var resp = await client.GetAsync($"/platform/schools/{_pg.SeededSchoolId}/subscription");
            resp.EnsureSuccessStatusCode();

            var bundle = (await resp.Content.ReadFromJsonAsync<PlatformSchoolSubscriptionDto>())!;
            Assert.Equal(_pg.SeededSchoolId, bundle.Subscription.SchoolId);
            // Open + Overdue both count toward open-invoices. Paid does not.
            Assert.True(bundle.Subscription.OpenInvoicesCount >= 2);

            Assert.Contains(bundle.RecentInvoices, i => i.Id == open.Id);
            Assert.Contains(bundle.RecentInvoices, i => i.Id == overdue.Id);
            Assert.Contains(bundle.RecentInvoices, i => i.Id == paid.Id);
        }
        finally
        {
            await DeleteInvoice(open.Id);
            await DeleteInvoice(overdue.Id);
            await DeleteInvoice(paid.Id);
        }
    }

    [Fact]
    public async Task GetForSchool_unknown_school_returns_404()
    {
        using var client = await PlatformAdminClient();
        var resp = await client.GetAsync($"/platform/schools/{Guid.NewGuid()}/subscription");
        Assert.Equal(HttpStatusCode.NotFound, resp.StatusCode);
    }

    [Fact]
    public async Task Subscriptions_list_includes_open_invoices_count_in_one_round_trip()
    {
        var open = await InsertInvoice(BillingInvoiceStatus.Open);
        try
        {
            using var client = await PlatformAdminClient();
            var resp = await client.GetAsync($"/platform/subscriptions?schoolId={_pg.SeededSchoolId}");
            resp.EnsureSuccessStatusCode();

            var rows = (await resp.Content.ReadFromJsonAsync<List<PlatformSubscriptionDto>>())!;
            var sub = Assert.Single(rows);
            Assert.True(sub.OpenInvoicesCount >= 1);
        }
        finally
        {
            await DeleteInvoice(open.Id);
        }
    }

    [Fact]
    public async Task Tiers_list_includes_schools_count_for_attached_tier()
    {
        using var client = await PlatformAdminClient();
        var resp = await client.GetAsync("/platform/tiers?includeInactive=true");
        resp.EnsureSuccessStatusCode();

        var tiers = (await resp.Content.ReadFromJsonAsync<List<PlatformTierDto>>())!;
        var starter = Assert.Single(tiers, t => t.Slug == "starter");
        // The seeded school is on starter (Trial), so the count must be ≥ 1.
        Assert.True(starter.SchoolsCount >= 1);
    }

    private async Task<BillingInvoice> InsertInvoice(BillingInvoiceStatus status)
    {
        await using var admin = _pg.CreateAdminContext();
        // SchoolSubscription is tenant-scoped — IgnoreQueryFilters lets the
        // test read across tenants without setting up a tenant context.
        var subId = await admin.SchoolSubscriptions
            .IgnoreQueryFilters()
            .Where(s => s.SchoolId == _pg.SeededSchoolId)
            .Select(s => s.Id)
            .FirstAsync();

        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var jitter = Random.Shared.Next(1, 1000);
        var periodStart = today.AddDays(-jitter);

        var invoice = new BillingInvoice
        {
            Id = Guid.CreateVersion7(),
            SchoolId = _pg.SeededSchoolId,
            SubscriptionId = subId,
            TierSlug = "starter",
            AmountKes = 5000m,
            BillingPeriodStart = periodStart,
            BillingPeriodEnd = periodStart.AddMonths(1),
            DueDate = periodStart.AddDays(5),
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
