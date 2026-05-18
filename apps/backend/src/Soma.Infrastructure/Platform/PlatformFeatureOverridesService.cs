using Microsoft.EntityFrameworkCore;
using Soma.Common.Abstractions;
using Soma.Common.Exceptions;
using Soma.Common.Features;
using Soma.Infrastructure.Persistence;
using Soma.Modules.Platform.Dtos;
using Soma.Modules.Platform.Entities;
using Soma.Modules.Platform.Services;

namespace Soma.Infrastructure.Platform;

// Operates against PlatformDbContext (BYPASSRLS) since feature_overrides has
// no tenant scope. Updates are routed through IFeatureOverrideProvider so the
// in-process cache and Redis snapshot stay in sync across API instances.
public sealed class PlatformFeatureOverridesService : IPlatformFeatureOverridesService
{
    private readonly PlatformDbContext _db;
    private readonly IClock _clock;
    private readonly IFeatureOverrideProvider _provider;

    public PlatformFeatureOverridesService(
        PlatformDbContext db,
        IClock clock,
        IFeatureOverrideProvider provider)
    {
        _db = db;
        _clock = clock;
        _provider = provider;
    }

    public async Task<IReadOnlyList<FeatureOverrideDto>> ListAsync(CancellationToken ct = default)
    {
        var rows = await _db.FeatureOverrides
            .OrderBy(r => r.FeatureCode)
            .ToListAsync(ct);
        return rows.Select(FeatureOverrideDto.From).ToList();
    }

    public async Task<FeatureOverrideDto> UpdateAsync(
        string featureCode,
        UpdateFeatureOverrideDto request,
        Guid actingUserId,
        CancellationToken ct = default)
    {
        if (!SomaFeatureRegistry.All.Contains(featureCode))
        {
            throw new NotFoundException("feature_override", featureCode);
        }

        var entity = await _db.FeatureOverrides
            .FirstOrDefaultAsync(r => r.FeatureCode == featureCode, ct)
            ?? throw new NotFoundException("feature_override", featureCode);

        entity.State = request.State;
        entity.MaintenanceMessage = request.State == FeatureOverrideState.ForceDisabled
            ? request.MaintenanceMessage?.Trim()
            : null;
        entity.UpdatedAt = _clock.UtcNow;
        entity.UpdatedBy = actingUserId;

        await _db.SaveChangesAsync(ct);
        await _provider.RebuildAndPublishAsync(ct);

        return FeatureOverrideDto.From(entity);
    }
}
