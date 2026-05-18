using Soma.Modules.Identity.Dtos.Public;

namespace Soma.Modules.Identity.Services;

public interface IPricingService
{
    Task<IReadOnlyList<SubscriptionTierDto>> ListTiersAsync(CancellationToken ct = default);
}
