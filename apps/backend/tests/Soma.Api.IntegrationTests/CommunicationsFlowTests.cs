using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Soma.Api.IntegrationTests.Fixtures;
using Soma.Common.Features;
using Soma.Modules.Communications.Dtos;
using Soma.Modules.Communications.Entities;
using Soma.Modules.Communications.Sms;
using Soma.Modules.Communications.Templates;
using Soma.Modules.Identity.Dtos.Auth;

namespace Soma.Api.IntegrationTests;

[Collection("Soma")]
public sealed class CommunicationsFlowTests
{
    private const string DevOwnerEmail = "owner@kilimani.local";
    private const string DevOwnerPassword = "change-me-in-prod";

    private static readonly IReadOnlyList<string> GrowthFeatures =
    [
        SomaFeatures.Students, SomaFeatures.Fees, SomaFeatures.Academics,
        SomaFeatures.Attendance, SomaFeatures.Timetable, SomaFeatures.Reports,
        SomaFeatures.Communications, SomaFeatures.BulkSms, SomaFeatures.AuditLog,
        SomaFeatures.DataExport, SomaFeatures.IdCards, SomaFeatures.CustomRoles,
    ];

    private readonly SomaWebFactory _factory;
    private readonly SeededPostgresFixture _pg;

    public CommunicationsFlowTests(SomaWebFactory factory, SeededPostgresFixture pg, RedisFixture redis)
    {
        factory.Bind(pg, redis);
        _factory = factory;
        _pg = pg;
    }

    [Fact]
    public void SmsTemplates_renders_known_template_with_placeholders()
    {
        var body = SmsTemplates.Render(SmsTemplates.FeesPaymentReceiptCode, new Dictionary<string, string>
        {
            ["amount"] = "5000",
            ["student"] = "Asha Mwangi",
            ["paid_at"] = "2026-05-13 09:30",
            ["receipt_number"] = "ABC123",
        });

        Assert.Contains("KES 5000", body);
        Assert.Contains("Asha Mwangi", body);
        Assert.Contains("ABC123", body);
        Assert.DoesNotContain("{{", body); // all placeholders substituted
    }

    [Fact]
    public void SmsTemplates_rejects_unknown_code()
    {
        Assert.Throws<ArgumentException>(() =>
            SmsTemplates.Render("not-a-template", new Dictionary<string, string>()));
    }

    [Fact]
    public async Task Send_bulk_sms_returns_402_when_tier_lacks_feature()
    {
        // Seeded school is on Starter tier — no feature:communications.
        using var client = await OwnerClient();

        var resp = await client.PostAsJsonAsync("/sms/send",
            new SendSmsDto([], SmsTemplates.FeesReminderCode,
                new Dictionary<string, string>()));

        Assert.Equal(HttpStatusCode.PaymentRequired, resp.StatusCode);
    }

    [Fact]
    public async Task Send_bulk_sms_with_growth_features_persists_and_sends()
    {
        using var client = ClientWithGrowthFeatures();

        var resp = await client.PostAsJsonAsync("/sms/send",
            new SendSmsDto(
                Recipients: ["0712345678", "+254 711 222 333"],
                TemplateCode: SmsTemplates.AttendanceAbsenceCode,
                Placeholders: new Dictionary<string, string>
                {
                    ["guardian"] = "Mrs. Mwangi",
                    ["student"] = "Asha",
                    ["date"] = "2026-05-13",
                }));

        resp.EnsureSuccessStatusCode();
        var sent = (await resp.Content.ReadFromJsonAsync<List<SmsMessageDto>>())!;
        Assert.Equal(2, sent.Count);
        Assert.All(sent, m =>
        {
            Assert.Equal(SmsStatus.Sent, m.Status);
            Assert.False(string.IsNullOrEmpty(m.ProviderMessageId));
            Assert.Contains("Asha", m.Body);
            Assert.DoesNotContain("{{", m.Body);
        });

        await CleanupSmsAsync(sent.Select(m => m.Id));
    }

    [Fact]
    public async Task Delivery_report_settles_message_and_is_idempotent()
    {
        using var client = ClientWithGrowthFeatures();
        var sendResp = await client.PostAsJsonAsync("/sms/send",
            new SendSmsDto(["0712345678"], SmsTemplates.FeesReminderCode,
                new Dictionary<string, string>
                {
                    ["guardian"] = "Mr. Otieno",
                    ["student"] = "Wanjiku",
                    ["amount"] = "5000",
                    ["due_date"] = "2026-06-01",
                }));
        var sent = (await sendResp.Content.ReadFromJsonAsync<List<SmsMessageDto>>())!;
        var providerId = sent[0].ProviderMessageId!;

        using var anon = _factory.ClientForSubdomain("kilimani");
        var report = new DeliveryReportDto(providerId, "Success", null, DateTimeOffset.UtcNow);

        var first = await anon.PostAsJsonAsync("/sms/delivery-report", report);
        Assert.Equal(HttpStatusCode.OK, first.StatusCode);

        // Duplicate report — idempotent no-op.
        var second = await anon.PostAsJsonAsync("/sms/delivery-report", report);
        Assert.Equal(HttpStatusCode.OK, second.StatusCode);

        await using var admin = _pg.CreateAdminContext();
        var stored = await admin.SmsMessages.IgnoreQueryFilters()
            .FirstAsync(m => m.Id == sent[0].Id);
        Assert.Equal(SmsStatus.Delivered, stored.Status);
        Assert.NotNull(stored.DeliveredAt);

        await CleanupSmsAsync([stored.Id]);
    }

    [Fact]
    public async Task Delivery_report_for_unknown_provider_id_returns_200_and_noops()
    {
        using var anon = _factory.ClientForSubdomain("kilimani");
        var resp = await anon.PostAsJsonAsync("/sms/delivery-report",
            new DeliveryReportDto("AT_unknown", "Success", null, DateTimeOffset.UtcNow));

        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
    }

    private HttpClient ClientWithGrowthFeatures()
    {
        // Mint a synthetic JWT with Growth-tier features so the seeded Starter
        // school can exercise the communications endpoints in tests.
        var token = TestJwt.MintSchoolToken(
            _factory.Services,
            userId: Guid.NewGuid(),
            schoolId: _pg.SeededSchoolId,
            roleSlug: "school_owner",
            permissions: [],
            features: GrowthFeatures);

        var client = _factory.ClientForSubdomain("kilimani");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    private async Task<HttpClient> OwnerClient()
    {
        var client = _factory.ClientForSubdomain("kilimani");
        var login = await client.PostAsJsonAsync("/auth/login", new LoginRequestDto(DevOwnerEmail, DevOwnerPassword));
        login.EnsureSuccessStatusCode();
        var body = (await login.Content.ReadFromJsonAsync<LoginResponseDto>())!;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", body.AccessToken);
        return client;
    }

    private async Task CleanupSmsAsync(IEnumerable<Guid> ids)
    {
        await using var admin = _pg.CreateAdminContext();
        var rows = await admin.SmsMessages.IgnoreQueryFilters()
            .Where(m => ids.Contains(m.Id)).ToListAsync();
        admin.SmsMessages.RemoveRange(rows);
        await admin.SaveChangesAsync();
    }
}
