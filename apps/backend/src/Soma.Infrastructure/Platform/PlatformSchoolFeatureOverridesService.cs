using Microsoft.EntityFrameworkCore;
using Soma.Common.Abstractions;
using Soma.Common.Exceptions;
using Soma.Common.Features;
using Soma.Infrastructure.Persistence;
using Soma.Modules.Platform.Dtos;
using Soma.Modules.Platform.Entities;
using Soma.Modules.Platform.Services;

namespace Soma.Infrastructure.Platform;

// Operates against PlatformDbContext (BYPASSRLS): per-school feature overrides
// are platform-managed metadata, not tenant data, so they're managed
// cross-tenant by platform admins.
//
// Writes go through IFeatureOverrideProvider.RebuildAndPublishAsync so the
// in-process snapshot and Redis blob stay in sync across API instances —
// otherwise other instances would keep serving stale per-school state until
// their 30-second TTL expired.
public sealed class PlatformSchoolFeatureOverridesService : IPlatformSchoolFeatureOverridesService
{
    private readonly PlatformDbContext _db;
    private readonly IClock _clock;
    private readonly IFeatureOverrideProvider _provider;

    public PlatformSchoolFeatureOverridesService(
        PlatformDbContext db,
        IClock clock,
        IFeatureOverrideProvider provider)
    {
        _db = db;
        _clock = clock;
        _provider = provider;
    }

    public async Task<IReadOnlyList<SchoolFeatureOverrideDto>> ListAsync(Guid schoolId, CancellationToken ct = default)
    {
        await EnsureSchoolExistsAsync(schoolId, ct);

        var existing = await _db.SchoolFeatureOverrides
            .AsNoTracking()
            .Where(r => r.SchoolId == schoolId)
            .ToDictionaryAsync(r => r.FeatureCode, ct);

        return SomaFeatureRegistry.All
            .OrderBy(code => code, StringComparer.Ordinal)
            .Select(code => existing.TryGetValue(code, out var row)
                ? new SchoolFeatureOverrideDto(
                    row.FeatureCode,
                    row.State,
                    row.MaintenanceMessage,
                    row.UpdatedAt,
                    row.UpdatedBy)
                : new SchoolFeatureOverrideDto(code, FeatureOverrideState.Default, null, null, null))
            .ToList();
    }

    public async Task<SchoolFeatureOverrideDto> UpsertAsync(
        Guid schoolId,
        string featureCode,
        UpsertSchoolFeatureOverrideDto request,
        Guid actingUserId,
        CancellationToken ct = default)
    {
        if (!SomaFeatureRegistry.All.Contains(featureCode))
        {
            throw new NotFoundException("feature_code", featureCode);
        }
        await EnsureSchoolExistsAsync(schoolId, ct);

        var entity = await _db.SchoolFeatureOverrides
            .FirstOrDefaultAsync(r => r.SchoolId == schoolId && r.FeatureCode == featureCode, ct);

        // Default = clear the override. Encoded as row absence so the snapshot
        // only carries active disables.
        if (request.State == FeatureOverrideState.Default)
        {
            if (entity is not null)
            {
                _db.SchoolFeatureOverrides.Remove(entity);
                await _db.SaveChangesAsync(ct);
                await _provider.RebuildAndPublishAsync(ct);
            }
            return new SchoolFeatureOverrideDto(featureCode, FeatureOverrideState.Default, null, null, null);
        }

        var now = _clock.UtcNow;
        var trimmedMessage = request.MaintenanceMessage?.Trim();

        if (entity is null)
        {
            entity = new SchoolFeatureOverride
            {
                Id = Guid.CreateVersion7(),
                SchoolId = schoolId,
                FeatureCode = featureCode,
                State = request.State,
                MaintenanceMessage = trimmedMessage,
                CreatedAt = now,
                CreatedBy = actingUserId,
            };
            _db.SchoolFeatureOverrides.Add(entity);
        }
        else
        {
            entity.State = request.State;
            entity.MaintenanceMessage = trimmedMessage;
            entity.UpdatedAt = now;
            entity.UpdatedBy = actingUserId;
        }

        await _db.SaveChangesAsync(ct);
        await _provider.RebuildAndPublishAsync(ct);

        return new SchoolFeatureOverrideDto(
            entity.FeatureCode,
            entity.State,
            entity.MaintenanceMessage,
            entity.UpdatedAt ?? entity.CreatedAt,
            entity.UpdatedBy ?? entity.CreatedBy);
    }

    private async Task EnsureSchoolExistsAsync(Guid schoolId, CancellationToken ct)
    {
        var exists = await _db.Schools.AnyAsync(s => s.Id == schoolId, ct);
        if (!exists)
        {
            throw new NotFoundException("school", schoolId.ToString());
        }
    }
}
