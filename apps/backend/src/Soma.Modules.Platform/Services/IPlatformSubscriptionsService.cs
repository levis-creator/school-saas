using Soma.Modules.Identity.Entities;
using Soma.Modules.Platform.Dtos;

namespace Soma.Modules.Platform.Services;

public interface IPlatformSubscriptionsService
{
    Task<IReadOnlyList<PlatformSubscriptionDto>> ListAsync(
        int page,
        int pageSize,
        Guid? schoolId,
        SubscriptionStatus? status,
        CancellationToken ct = default);

    Task<PlatformSubscriptionDto?> GetAsync(Guid id, CancellationToken ct = default);

    // Bundled view for the school-detail Subscription tab — returns the
    // school's current subscription plus its most recent invoices in one
    // round trip. Null when the school has no subscription row at all.
    Task<PlatformSchoolSubscriptionDto?> GetForSchoolAsync(Guid schoolId, CancellationToken ct = default);

    Task<IReadOnlyList<SubscriptionTierDto>> ListTiersAsync(CancellationToken ct = default);

    Task<PlatformSubscriptionDto> CreateAsync(
        CreateSubscriptionDto request,
        CancellationToken ct = default);

    Task<PlatformSubscriptionDto> ChangeTierAsync(
        Guid id,
        ChangeSubscriptionTierDto request,
        CancellationToken ct = default);

    Task SuspendAsync(Guid id, SuspendSubscriptionDto request, CancellationToken ct = default);

    Task ReactivateAsync(Guid id, CancellationToken ct = default);

    Task CancelAsync(Guid id, CancelSubscriptionDto request, CancellationToken ct = default);
}
