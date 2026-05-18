namespace Soma.Common.Abstractions;

// Read-side abstraction for the global feature-override layer. Consumed by
// the permission resolver at login (to bake the result into the JWT) and by
// the per-request feature handler (to support instant kill propagation).
//
// Implementations are expected to be singleton with internal caching so the
// hot path (authorization handler on every request) does not hit Postgres.
public interface IFeatureOverrideProvider
{
    ValueTask<FeatureOverrideSnapshot> GetSnapshotAsync(CancellationToken ct = default);

    // Called by the admin write-side after upserts and by the startup catalog
    // sync after seeding. Reloads from the source of truth (Postgres), refreshes
    // the cache, and notifies other API instances via the pub/sub channel.
    Task RebuildAndPublishAsync(CancellationToken ct = default);
}
