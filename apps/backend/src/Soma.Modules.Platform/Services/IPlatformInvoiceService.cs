using Soma.Common.Dtos;
using Soma.Modules.Platform.Dtos;

namespace Soma.Modules.Platform.Services;

public interface IPlatformInvoiceService
{
    Task<PaginatedResponse<PlatformInvoiceDto>> ListAsync(
        ListPlatformInvoicesQueryDto query,
        CancellationToken ct = default);

    Task<PlatformInvoiceDto> MarkPaidAsync(
        Guid id,
        MarkInvoicePaidDto request,
        CancellationToken ct = default);

    Task<PlatformInvoiceDto> VoidAsync(
        Guid id,
        VoidInvoiceDto request,
        CancellationToken ct = default);

    Task<IReadOnlyList<PlatformInvoiceDto>> ListForSchoolAsync(
        Guid schoolId,
        int limit,
        CancellationToken ct = default);
}
