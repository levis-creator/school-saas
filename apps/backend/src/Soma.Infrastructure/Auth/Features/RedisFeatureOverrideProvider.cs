using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Soma.Common.Abstractions;
using Soma.Infrastructure.Persistence;
using Soma.Modules.Platform.Entities;
using StackExchange.Redis;

namespace Soma.Infrastructure.Auth.Features;

// Singleton provider for the global feature-override snapshot.
//
// Read path: in-process volatile cache -> Redis snapshot key -> Postgres.
// Write path (admin or sync): RebuildAndPublishAsync reloads from Postgres,
// updates Redis, publishes pub/sub so other API instances drop their cache.
//
// Redis is optional. When IConnectionMultiplexer isn't registered we fall back
// to scope-per-call Postgres reads with no caching (test / minimal-dev mode).
public sealed class RedisFeatureOverrideProvider : IFeatureOverrideProvider, IAsyncDisposable
{
    public const string RedisSnapshotKey = "feature_overrides:snapshot";
    public const string RedisChangedChannel = "feature_overrides:changed";

    private readonly IServiceScopeFactory _scopes;
    private readonly IConnectionMultiplexer? _redis;
    private readonly ILogger<RedisFeatureOverrideProvider> _logger;
    private readonly SemaphoreSlim _refreshLock = new(1, 1);

    private FeatureOverrideSnapshot? _cached;
    private DateTimeOffset _cachedAt;
    private ChannelMessageQueue? _subscription;

    // Bounds how long an instance trusts its in-process cache when no
    // invalidation arrives via pub/sub. Short enough to recover from a missed
    // notification within a minute; long enough to make caching meaningful.
    public static readonly TimeSpan InProcessTtl = TimeSpan.FromSeconds(30);

    public RedisFeatureOverrideProvider(
        IServiceScopeFactory scopes,
        ILogger<RedisFeatureOverrideProvider> logger,
        IConnectionMultiplexer? redis = null)
    {
        _scopes = scopes;
        _logger = logger;
        _redis = redis;
    }

    public async ValueTask<FeatureOverrideSnapshot> GetSnapshotAsync(CancellationToken ct = default)
    {
        if (_cached is not null && DateTimeOffset.UtcNow - _cachedAt < InProcessTtl)
        {
            return _cached;
        }

        await _refreshLock.WaitAsync(ct);
        try
        {
            if (_cached is not null && DateTimeOffset.UtcNow - _cachedAt < InProcessTtl)
            {
                return _cached;
            }

            EnsureSubscribed();

            var snapshot = await LoadFromRedisAsync() ?? await LoadFromDatabaseAsync(ct);
            _cached = snapshot;
            _cachedAt = DateTimeOffset.UtcNow;
            return snapshot;
        }
        finally
        {
            _refreshLock.Release();
        }
    }

    public async Task RebuildAndPublishAsync(CancellationToken ct = default)
    {
        var snapshot = await LoadFromDatabaseAsync(ct);

        if (_redis is not null)
        {
            try
            {
                var db = _redis.GetDatabase();
                await db.StringSetAsync(RedisSnapshotKey, Serialize(snapshot));
                await _redis.GetSubscriber().PublishAsync(
                    RedisChannel.Literal(RedisChangedChannel),
                    RedisValue.EmptyString);
            }
            catch (RedisException ex)
            {
                _logger.LogWarning(ex, "Failed to publish feature-override refresh to Redis; relying on TTL.");
            }
        }

        _cached = snapshot;
        _cachedAt = DateTimeOffset.UtcNow;
    }

    private void EnsureSubscribed()
    {
        if (_redis is null || _subscription is not null)
        {
            return;
        }

        try
        {
            var sub = _redis.GetSubscriber();
            _subscription = sub.Subscribe(RedisChannel.Literal(RedisChangedChannel));
            _subscription.OnMessage(_ =>
            {
                _cached = null;
                _cachedAt = DateTimeOffset.MinValue;
            });
        }
        catch (RedisException ex)
        {
            _logger.LogWarning(ex, "Could not subscribe to feature-override change channel; cache will fall back to TTL.");
        }
    }

    private async Task<FeatureOverrideSnapshot?> LoadFromRedisAsync()
    {
        if (_redis is null)
        {
            return null;
        }

        try
        {
            var db = _redis.GetDatabase();
            var value = await db.StringGetAsync(RedisSnapshotKey);
            if (!value.HasValue)
            {
                return null;
            }
            return Deserialize(value!);
        }
        catch (RedisException ex)
        {
            _logger.LogWarning(ex, "Failed to read feature-override snapshot from Redis; falling back to database.");
            return null;
        }
    }

    private async Task<FeatureOverrideSnapshot> LoadFromDatabaseAsync(CancellationToken ct)
    {
        using var scope = _scopes.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PlatformDbContext>();

        var rows = await db.FeatureOverrides
            .AsNoTracking()
            .Where(r => r.State != FeatureOverrideState.Default)
            .Select(r => new { r.FeatureCode, r.State, r.MaintenanceMessage })
            .ToListAsync(ct);

        var forcedOff = new Dictionary<string, string?>(StringComparer.Ordinal);
        var forcedOn = new HashSet<string>(StringComparer.Ordinal);
        foreach (var row in rows)
        {
            if (row.State == FeatureOverrideState.ForceDisabled)
            {
                forcedOff[row.FeatureCode] = row.MaintenanceMessage;
            }
            else if (row.State == FeatureOverrideState.ForceEnabled)
            {
                forcedOn.Add(row.FeatureCode);
            }
        }

        return new FeatureOverrideSnapshot(forcedOff, forcedOn);
    }

    private static string Serialize(FeatureOverrideSnapshot snapshot)
    {
        var dto = new SerializedSnapshot(
            snapshot.ForcedOff.ToDictionary(kv => kv.Key, kv => kv.Value),
            snapshot.ForcedOn.ToArray());
        return JsonSerializer.Serialize(dto);
    }

    private static FeatureOverrideSnapshot Deserialize(string json)
    {
        var dto = JsonSerializer.Deserialize<SerializedSnapshot>(json)
            ?? new SerializedSnapshot(new Dictionary<string, string?>(), Array.Empty<string>());
        return new FeatureOverrideSnapshot(
            dto.ForcedOff,
            new HashSet<string>(dto.ForcedOn, StringComparer.Ordinal));
    }

    public async ValueTask DisposeAsync()
    {
        if (_subscription is not null)
        {
            await _subscription.UnsubscribeAsync();
        }
        _refreshLock.Dispose();
    }

    private sealed record SerializedSnapshot(
        Dictionary<string, string?> ForcedOff,
        string[] ForcedOn);
}
