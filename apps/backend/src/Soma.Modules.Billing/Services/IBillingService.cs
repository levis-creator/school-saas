using Soma.Modules.Billing.Dtos;

namespace Soma.Modules.Billing.Services;

public interface IBillingService
{
    Task<SubscriptionStateDto> GetCurrentAsync(CancellationToken ct = default);

    Task<SubscriptionStateDto> ChangeTierAsync(ChangeTierDto request, CancellationToken ct = default);

    Task<IReadOnlyList<BillingInvoiceDto>> ListInvoicesAsync(int page, int pageSize, CancellationToken ct = default);

    Task<BillingInvoiceDto> IssueRenewalInvoiceAsync(CancellationToken ct = default);
}
