namespace Soma.Modules.Communications.Sms;

// Africa's Talking SMS abstraction. Production swaps in AfricasTalkingClient.
public interface ISmsClient
{
    string ProviderName { get; }

    Task<SmsSendResult> SendAsync(SmsSendRequest request, CancellationToken ct = default);
}

public sealed record SmsSendRequest(
    Guid SchoolId,
    string Recipient,
    string Body);

public sealed record SmsSendResult(
    bool Accepted,
    string? ProviderMessageId,
    string? FailureReason);
