using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Soma.Api.IntegrationTests.Fixtures;
using Soma.Modules.Fees.Dtos;
using Soma.Modules.Fees.Entities;
using Soma.Modules.Fees.Mpesa;
using Soma.Modules.Fees.Services;
using Soma.Modules.Identity.Dtos.Auth;

namespace Soma.Api.IntegrationTests;

[Collection("Soma")]
public sealed class FeesFlowTests
{
    private const string DevOwnerEmail = "owner@kilimani.local";
    private const string DevOwnerPassword = "change-me-in-prod";

    private readonly SomaWebFactory _factory;
    private readonly SeededPostgresFixture _pg;

    public FeesFlowTests(SomaWebFactory factory, SeededPostgresFixture pg, RedisFixture redis)
    {
        factory.Bind(pg, redis);
        _factory = factory;
        _pg = pg;
    }

    [Fact]
    public async Task Create_structure_then_assign_then_initiate_mpesa_round_trip()
    {
        using var client = await OwnerClient();

        var structureResp = await client.PostAsJsonAsync("/fees/structures",
            new CreateFeeStructureDto(
                Name: $"Term-{Guid.NewGuid():N}".Substring(0, 12),
                AcademicYear: "2026",
                Items: [new FeeStructureItemDto("Tuition", 12_000m), new FeeStructureItemDto("Lunch", 3_000m)]));
        Assert.Equal(HttpStatusCode.Created, structureResp.StatusCode);
        var structure = (await structureResp.Content.ReadFromJsonAsync<FeeStructureResponseDto>())!;
        Assert.Equal(15_000m, structure.TotalKes);

        var assignResp = await client.PostAsJsonAsync("/fees/assignments",
            new AssignFeeDto(StudentId: Guid.CreateVersion7(),
                FeeStructureId: structure.Id,
                DueDate: DateOnly.FromDateTime(DateTime.UtcNow.AddMonths(1))));
        Assert.Equal(HttpStatusCode.Created, assignResp.StatusCode);
        var assignment = (await assignResp.Content.ReadFromJsonAsync<FeeAssignmentResponseDto>())!;
        Assert.Equal(15_000m, assignment.OutstandingKes);

        var stkResp = await client.PostAsJsonAsync($"/fees/assignments/{assignment.Id}/mpesa/stk-push",
            new InitiateMpesaDto("0712345678", 5_000m));
        stkResp.EnsureSuccessStatusCode();
        var stk = (await stkResp.Content.ReadFromJsonAsync<MpesaInitiationResponseDto>())!;
        Assert.False(string.IsNullOrEmpty(stk.CheckoutRequestId));

        // Cleanup
        await CleanupAsync(structure.Id, assignment.Id, stk.CheckoutRequestId);
    }

    [Fact]
    public async Task Mpesa_callback_settles_payment_and_is_idempotent()
    {
        using var client = await OwnerClient();
        var structureResp = await client.PostAsJsonAsync("/fees/structures",
            new CreateFeeStructureDto(
                Name: $"Idem-{Guid.NewGuid():N}".Substring(0, 12),
                AcademicYear: "2026",
                Items: [new FeeStructureItemDto("Tuition", 10_000m)]));
        var structure = (await structureResp.Content.ReadFromJsonAsync<FeeStructureResponseDto>())!;
        var assignResp = await client.PostAsJsonAsync("/fees/assignments",
            new AssignFeeDto(Guid.CreateVersion7(), structure.Id,
                DateOnly.FromDateTime(DateTime.UtcNow.AddMonths(1))));
        var assignment = (await assignResp.Content.ReadFromJsonAsync<FeeAssignmentResponseDto>())!;

        var stkResp = await client.PostAsJsonAsync($"/fees/assignments/{assignment.Id}/mpesa/stk-push",
            new InitiateMpesaDto("0712345678", 10_000m));
        var stk = (await stkResp.Content.ReadFromJsonAsync<MpesaInitiationResponseDto>())!;

        // Callback hits an anonymous endpoint — no auth header required.
        using var callbackClient = _factory.ClientForSubdomain("kilimani");

        var callbackBody = BuildSuccessCallback(stk.CheckoutRequestId, "ABC123XY");
        var first = await callbackClient.PostAsJsonAsync("/mpesa/callback/stk", callbackBody);
        Assert.Equal(HttpStatusCode.OK, first.StatusCode);

        // Duplicate callback — Daraja retries the same body several times.
        var second = await callbackClient.PostAsJsonAsync("/mpesa/callback/stk", callbackBody);
        Assert.Equal(HttpStatusCode.OK, second.StatusCode);

        // Verify exactly one payment row and the assignment is fully paid.
        await using var admin = _pg.CreateAdminContext();
        var payments = await admin.Payments
            .IgnoreQueryFilters()
            .Where(p => p.FeeAssignmentId == assignment.Id)
            .ToListAsync();
        Assert.Single(payments);
        Assert.Equal(10_000m, payments[0].AmountKes);
        Assert.Equal("ABC123XY", payments[0].ExternalReference);

        var settled = await admin.FeeAssignments
            .IgnoreQueryFilters()
            .FirstAsync(a => a.Id == assignment.Id);
        Assert.Equal(FeeAssignmentStatus.Paid, settled.Status);
        Assert.Equal(10_000m, settled.PaidKes);

        // Cleanup
        await CleanupAsync(structure.Id, assignment.Id, stk.CheckoutRequestId);
    }

    [Fact]
    public async Task Mpesa_callback_with_unknown_checkout_request_returns_200_and_noops()
    {
        using var callbackClient = _factory.ClientForSubdomain("kilimani");

        var body = BuildSuccessCallback("ws_CO_unknown_xyz", "MOCK999");
        var resp = await callbackClient.PostAsJsonAsync("/mpesa/callback/stk", body);

        // §11: callback ALWAYS returns 200 + ResultCode 0, even when there is
        // nothing to reconcile. Daraja stops retrying once it sees 200.
        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
    }

    [Fact]
    public async Task Initiate_mpesa_rejects_invalid_phone_number()
    {
        using var client = await OwnerClient();
        var structureResp = await client.PostAsJsonAsync("/fees/structures",
            new CreateFeeStructureDto(
                $"Phn-{Guid.NewGuid():N}".Substring(0, 12), "2026",
                [new FeeStructureItemDto("Tuition", 5_000m)]));
        var structure = (await structureResp.Content.ReadFromJsonAsync<FeeStructureResponseDto>())!;
        var assignResp = await client.PostAsJsonAsync("/fees/assignments",
            new AssignFeeDto(Guid.CreateVersion7(), structure.Id,
                DateOnly.FromDateTime(DateTime.UtcNow.AddMonths(1))));
        var assignment = (await assignResp.Content.ReadFromJsonAsync<FeeAssignmentResponseDto>())!;

        var resp = await client.PostAsJsonAsync($"/fees/assignments/{assignment.Id}/mpesa/stk-push",
            new InitiateMpesaDto("not-a-phone", 1_000m));
        Assert.Equal(HttpStatusCode.BadRequest, resp.StatusCode);

        await CleanupAsync(structure.Id, assignment.Id, null);
    }

    private static MpesaCallbackDto BuildSuccessCallback(string checkoutRequestId, string receipt) =>
        new(new MpesaCallbackBody(new MpesaStkCallback(
            MerchantRequestID: "mr_test",
            CheckoutRequestID: checkoutRequestId,
            ResultCode: 0,
            ResultDesc: "The service request is processed successfully.",
            CallbackMetadata: new MpesaCallbackMetadata(
            [
                new MpesaCallbackItem("Amount", 10_000m),
                new MpesaCallbackItem("MpesaReceiptNumber", receipt),
                new MpesaCallbackItem("TransactionDate", 20260513070000L),
                new MpesaCallbackItem("PhoneNumber", "254712345678"),
            ]))));

    private async Task<HttpClient> OwnerClient()
    {
        var client = _factory.ClientForSubdomain("kilimani");
        var login = await client.PostAsJsonAsync("/auth/login", new LoginRequestDto(DevOwnerEmail, DevOwnerPassword));
        login.EnsureSuccessStatusCode();
        var body = (await login.Content.ReadFromJsonAsync<LoginResponseDto>())!;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", body.AccessToken);
        return client;
    }

    private async Task CleanupAsync(Guid structureId, Guid assignmentId, string? checkoutRequestId)
    {
        await using var admin = _pg.CreateAdminContext();
        var payments = await admin.Payments.IgnoreQueryFilters()
            .Where(p => p.FeeAssignmentId == assignmentId).ToListAsync();
        admin.Payments.RemoveRange(payments);

        if (!string.IsNullOrEmpty(checkoutRequestId))
        {
            var checkouts = await admin.MpesaCheckoutRequests.IgnoreQueryFilters()
                .Where(c => c.CheckoutRequestId == checkoutRequestId).ToListAsync();
            admin.MpesaCheckoutRequests.RemoveRange(checkouts);
        }

        var assignment = await admin.FeeAssignments.IgnoreQueryFilters()
            .FirstOrDefaultAsync(a => a.Id == assignmentId);
        if (assignment is not null)
        {
            admin.FeeAssignments.Remove(assignment);
        }

        var items = await admin.FeeStructureItems.IgnoreQueryFilters()
            .Where(i => i.FeeStructureId == structureId).ToListAsync();
        admin.FeeStructureItems.RemoveRange(items);

        var structure = await admin.FeeStructures.IgnoreQueryFilters()
            .FirstOrDefaultAsync(s => s.Id == structureId);
        if (structure is not null)
        {
            admin.FeeStructures.Remove(structure);
        }

        await admin.SaveChangesAsync();
    }
}
