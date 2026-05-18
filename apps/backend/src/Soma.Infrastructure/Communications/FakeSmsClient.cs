using Soma.Modules.Communications.Sms;

namespace Soma.Infrastructure.Communications;

// Dev / test client — returns a synthetic ProviderMessageId without hitting
// Africa's Talking. Real production swaps in AfricasTalkingSmsClient with the
// per-school credentials encrypted via IDataProtector (Phase 16).
public sealed class FakeSmsClient : ISmsClient
{
    public string ProviderName => "fake";

    public Task<SmsSendResult> SendAsync(SmsSendRequest request, CancellationToken ct = default)
    {
        var providerId = $"AT{Guid.NewGuid():N}".Substring(0, 18);
        return Task.FromResult(new SmsSendResult(
            Accepted: true,
            ProviderMessageId: providerId,
            FailureReason: null));
    }
}
