using Soma.Modules.Communications.Dtos;
using Soma.Modules.Communications.Sms;

namespace Soma.Modules.Communications.Services;

public interface ICommunicationsService
{
    Task<IReadOnlyList<SmsMessageDto>> SendBulkSmsAsync(SendSmsDto request, CancellationToken ct = default);

    Task<IReadOnlyList<SmsMessageDto>> ListSmsAsync(int page, int pageSize, CancellationToken ct = default);

    Task HandleDeliveryReportAsync(DeliveryReportDto report, CancellationToken ct = default);
}
