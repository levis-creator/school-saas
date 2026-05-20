using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Soma.Common.Abstractions;
using Soma.Common.Features;
using Soma.Modules.Platform.Entities;

namespace Soma.Infrastructure.Persistence.Seeders;

// Idempotent catalog sync invoked on every API startup. Ensures one row per
// code in SomaFeatureRegistry.All so the platform-admin "Features" page always
// shows every registered feature without manual seeding. NOT gated by
// SOMA_SEED — this is catalog reconciliation, not data seeding.
//
// Orphans (rows whose feature_code is no longer in SomaFeatures.cs) are left
// in place and surfaced as warnings, since auto-deleting would lose audit
// history of their prior override state.
public sealed class FeatureOverrideCatalogSync
{
    private readonly PlatformDbContext _db;
    private readonly IClock _clock;
    private readonly IFeatureOverrideProvider _provider;
    private readonly ILogger<FeatureOverrideCatalogSync> _logger;

    // Postgres advisory-lock key. Constant so concurrent startup of two API
    // instances doesn't race the catch-up insert. The number itself is
    // arbitrary; only its uniqueness within the Soma codebase matters.
    private const long AdvisoryLockKey = 723847152L;

    public FeatureOverrideCatalogSync(
        PlatformDbContext db,
        IClock clock,
        IFeatureOverrideProvider provider,
        ILogger<FeatureOverrideCatalogSync> logger)
    {
        _db = db;
        _clock = clock;
        _provider = provider;
        _logger = logger;
    }

    public async Task SyncAsync(CancellationToken ct = default)
    {
        // NpgsqlRetryingExecutionStrategy refuses queries inside a user-managed
        // transaction unless the whole unit is wrapped in the strategy's
        // ExecuteAsync. If we retry, we re-acquire the advisory lock and
        // re-read existing rows from scratch — that's intentional, the lock
        // serialises concurrent startups and the read is idempotent.
        var strategy = _db.Database.CreateExecutionStrategy();
        await strategy.ExecuteAsync(async (token) =>
        {
            await using var tx = await _db.Database.BeginTransactionAsync(token);
            await _db.Database.ExecuteSqlRawAsync(
                "SELECT pg_advisory_xact_lock({0})", new object[] { AdvisoryLockKey }, token);

            var existing = await _db.FeatureOverrides
                .Select(r => r.FeatureCode)
                .ToListAsync(token);
            var existingSet = new HashSet<string>(existing, StringComparer.Ordinal);

            var toAdd = SomaFeatureRegistry.All
                .Where(code => !existingSet.Contains(code))
                .Select(code => new FeatureOverride
                {
                    Id = Guid.CreateVersion7(),
                    FeatureCode = code,
                    State = FeatureOverrideState.Default,
                    MaintenanceMessage = null,
                    CreatedAt = _clock.UtcNow,
                    CreatedBy = null,
                })
                .ToList();

            if (toAdd.Count > 0)
            {
                _db.FeatureOverrides.AddRange(toAdd);
                await _db.SaveChangesAsync(token);
                _logger.LogInformation(
                    "feature_override_catalog_synced: inserted {Count} new feature rows",
                    toAdd.Count);
            }

            var registry = new HashSet<string>(SomaFeatureRegistry.All, StringComparer.Ordinal);
            foreach (var orphan in existingSet.Where(code => !registry.Contains(code)))
            {
                _logger.LogWarning(
                    "feature_override_orphan: '{FeatureCode}' exists in feature_overrides but not in SomaFeatures registry",
                    orphan);
            }

            await tx.CommitAsync(token);
        }, ct);

        // Republish happens outside the retried unit — it touches the in-memory
        // cache, not the DB, and we only want one publish per successful sync.
        await _provider.RebuildAndPublishAsync(ct);
    }
}
