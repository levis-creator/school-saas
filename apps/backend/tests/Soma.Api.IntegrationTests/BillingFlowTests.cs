using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Soma.Api.IntegrationTests.Fixtures;
using Soma.Modules.Billing.Dtos;
using Soma.Modules.Billing.Entities;
using Soma.Modules.Identity.Dtos.Auth;

namespace Soma.Api.IntegrationTests;

[Collection("Soma")]
public sealed class BillingFlowTests
{
    private const string DevOwnerEmail = "owner@kilimani.local";
    private const string DevOwnerPassword = "change-me-in-prod";

    private readonly SomaWebFactory _factory;
    private readonly SeededPostgresFixture _pg;

    public BillingFlowTests(SomaWebFactory factory, SeededPostgresFixture pg, RedisFixture redis)
    {
        factory.Bind(pg, redis);
        _factory = factory;
        _pg = pg;
    }

    [Fact]
    public async Task Subscription_state_for_seeded_owner_returns_starter()
    {
        using var client = await OwnerClient();

        var resp = await client.GetAsync("/billing/subscription");

        resp.EnsureSuccessStatusCode();
        var state = (await resp.Content.ReadFromJsonAsync<SubscriptionStateDto>())!;
        Assert.Equal("starter", state.TierSlug);
        Assert.NotEqual(Guid.Empty, state.SubscriptionId);
    }

    [Fact]
    public async Task Change_tier_to_growth_persists_and_audits_upgrade()
    {
        using var client = await OwnerClient();

        var resp = await client.PostAsJsonAsync(
            "/billing/subscription/change-tier",
            new ChangeTierDto("growth"));

        resp.EnsureSuccessStatusCode();
        var state = (await resp.Content.ReadFromJsonAsync<SubscriptionStateDto>())!;
        Assert.Equal("growth", state.TierSlug);

        await using var admin = _pg.CreateAdminContext();
        var event_ = await admin.AuditLogs.IgnoreQueryFilters()
            .Where(a => a.SchoolId == _pg.SeededSchoolId && a.Code == "subscription.upgraded")
            .OrderByDescending(a => a.CreatedAt)
            .FirstOrDefaultAsync();
        Assert.NotNull(event_);

        // Revert so other tests in the collection see starter.
        await ResetToStarterAsync();
    }

    [Fact]
    public async Task Change_tier_to_unknown_slug_returns_404()
    {
        using var client = await OwnerClient();

        var resp = await client.PostAsJsonAsync(
            "/billing/subscription/change-tier",
            new ChangeTierDto("imaginary-tier"));

        Assert.Equal(HttpStatusCode.NotFound, resp.StatusCode);
    }

    [Fact]
    public async Task Issue_renewal_invoice_creates_invoice_then_409_on_same_period()
    {
        using var client = await OwnerClient();

        var first = await client.PostAsJsonAsync("/billing/invoices/renew", new { });
        first.EnsureSuccessStatusCode();
        var invoice = (await first.Content.ReadFromJsonAsync<BillingInvoiceDto>())!;
        Assert.Equal(BillingInvoiceStatus.Open, invoice.Status);

        var second = await client.PostAsJsonAsync("/billing/invoices/renew", new { });
        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);

        // List shows the invoice we just issued.
        var listResp = await client.GetAsync("/billing/invoices");
        listResp.EnsureSuccessStatusCode();
        var list = (await listResp.Content.ReadFromJsonAsync<List<BillingInvoiceDto>>())!;
        Assert.Contains(list, x => x.Id == invoice.Id);

        await CleanupInvoicesAsync();
    }

    [Fact]
    public async Task Billing_subscription_requires_auth_returns_401_anon()
    {
        using var client = _factory.ClientForSubdomain("kilimani");

        var resp = await client.GetAsync("/billing/subscription");

        Assert.Equal(HttpStatusCode.Unauthorized, resp.StatusCode);
    }

    private async Task<HttpClient> OwnerClient()
    {
        var client = _factory.ClientForSubdomain("kilimani");
        var login = await client.PostAsJsonAsync("/auth/login",
            new LoginRequestDto(DevOwnerEmail, DevOwnerPassword));
        login.EnsureSuccessStatusCode();
        var body = (await login.Content.ReadFromJsonAsync<LoginResponseDto>())!;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", body.AccessToken);
        return client;
    }

    private async Task ResetToStarterAsync()
    {
        await using var admin = _pg.CreateAdminContext();
        var starter = await admin.SubscriptionTiers.IgnoreQueryFilters()
            .FirstAsync(t => t.Slug == "starter");
        var sub = await admin.SchoolSubscriptions.IgnoreQueryFilters()
            .Where(s => s.SchoolId == _pg.SeededSchoolId)
            .OrderByDescending(s => s.StartedAt)
            .FirstAsync();
        if (sub.TierId != starter.Id)
        {
            sub.TierId = starter.Id;
            await admin.SaveChangesAsync();
        }
    }

    private async Task CleanupInvoicesAsync()
    {
        await using var admin = _pg.CreateAdminContext();
        var rows = await admin.BillingInvoices.IgnoreQueryFilters()
            .Where(i => i.SchoolId == _pg.SeededSchoolId)
            .ToListAsync();
        admin.BillingInvoices.RemoveRange(rows);
        await admin.SaveChangesAsync();
    }
}
