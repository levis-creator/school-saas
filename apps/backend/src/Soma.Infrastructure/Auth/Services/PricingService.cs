using Microsoft.EntityFrameworkCore;
using Soma.Infrastructure.Persistence;
using Soma.Modules.Identity.Dtos.Public;
using Soma.Modules.Identity.Services;

namespace Soma.Infrastructure.Auth.Services;

public sealed class PricingService : IPricingService
{
    private readonly PlatformDbContext _db;

    public PricingService(PlatformDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<SubscriptionTierDto>> ListTiersAsync(CancellationToken ct = default) =>
        await _db.SubscriptionTiers
            .Where(t => t.IsActive)
            .OrderBy(t => t.SortOrder)
            .Select(t => SubscriptionTierDto.From(t))
            .ToListAsync(ct);
}
