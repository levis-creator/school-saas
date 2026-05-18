using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Soma.Common.Exceptions;
using Soma.Common.Features;
using Soma.Infrastructure.Persistence;
using Soma.Modules.Audit.Entities;
using Soma.Modules.Audit.Services;
using Soma.Modules.Identity.Entities;
using Soma.Modules.Platform.Dtos;
using Soma.Modules.Platform.Services;

namespace Soma.Infrastructure.Platform;

// Tier-catalog CRUD. Runs against PlatformDbContext (BYPASSRLS) — the catalog
// is global, not per-tenant, and only platform operators can touch it.
public sealed class PlatformTiersService : IPlatformTiersService
{
    private readonly PlatformDbContext _db;
    private readonly IPlatformAuditService _audit;

    public PlatformTiersService(PlatformDbContext db, IPlatformAuditService audit)
    {
        _db = db;
        _audit = audit;
    }

    // SchoolSubscription statuses that count as "attached" to a tier for the
    // SchoolsCount aggregate. Cancelled/Suspended schools don't draw on the
    // tier any more, so we exclude them from the warning UI's denominator.
    private static readonly SubscriptionStatus[] AttachedStatuses =
    [
        SubscriptionStatus.Trial,
        SubscriptionStatus.Active,
        SubscriptionStatus.PastDue,
    ];

    public async Task<IReadOnlyList<PlatformTierDto>> ListAsync(bool includeInactive, CancellationToken ct = default)
    {
        var query = _db.SubscriptionTiers.AsQueryable();
        if (!includeInactive)
        {
            query = query.Where(t => t.IsActive);
        }

        var rows = await query
            .OrderBy(t => t.SortOrder)
            .ThenBy(t => t.Name)
            .ToListAsync(ct);

        var counts = await LoadSchoolsCountsAsync(rows.Select(r => r.Id), ct);
        return rows.Select(t => ToDto(t, counts)).ToList();
    }

    public async Task<PlatformTierDto?> GetAsync(Guid id, CancellationToken ct = default)
    {
        var row = await _db.SubscriptionTiers.FirstOrDefaultAsync(t => t.Id == id, ct);
        if (row is null)
        {
            return null;
        }
        var counts = await LoadSchoolsCountsAsync([row.Id], ct);
        return ToDto(row, counts);
    }

    public async Task<PlatformTierDto> CreateAsync(CreateTierDto request, CancellationToken ct = default)
    {
        var slug = request.Slug.Trim().ToLowerInvariant();
        var slugTaken = await _db.SubscriptionTiers.AnyAsync(t => t.Slug == slug, ct);
        if (slugTaken)
        {
            throw new ConflictException($"A tier with slug '{slug}' already exists.");
        }

        var entity = new SubscriptionTier
        {
            Id = Guid.CreateVersion7(),
            Slug = slug,
            Name = request.Name.Trim(),
            MonthlyPriceKes = request.MonthlyPriceKes,
            Features = NormalizeFeatures(request.Features),
            SortOrder = request.SortOrder,
            IsActive = request.IsActive,
            MaxStudents = request.MaxStudents,
            MaxStaff = request.MaxStaff,
        };
        _db.SubscriptionTiers.Add(entity);
        await _db.SaveChangesAsync(ct);

        await _audit.LogAsync(
            entityType: nameof(SubscriptionTier),
            entityId: entity.Id.ToString(),
            action: AuditAction.BusinessEvent,
            code: "platform.tiers.create",
            afterJson: TierAuditPayload(entity),
            ct: ct);

        return await ToDtoWithCountAsync(entity, ct);
    }

    public async Task<PlatformTierDto> UpdateAsync(Guid id, UpdateTierDto request, CancellationToken ct = default)
    {
        var entity = await LoadOrThrowAsync(id, ct);

        var before = TierAuditPayload(entity);

        entity.Name = request.Name.Trim();
        entity.MonthlyPriceKes = request.MonthlyPriceKes;
        entity.Features = NormalizeFeatures(request.Features);
        entity.SortOrder = request.SortOrder;
        entity.MaxStudents = request.MaxStudents;
        entity.MaxStaff = request.MaxStaff;

        await _db.SaveChangesAsync(ct);

        await _audit.LogAsync(
            entityType: nameof(SubscriptionTier),
            entityId: entity.Id.ToString(),
            action: AuditAction.BusinessEvent,
            code: "platform.tiers.update",
            beforeJson: before,
            afterJson: TierAuditPayload(entity),
            ct: ct);

        return await ToDtoWithCountAsync(entity, ct);
    }

    public async Task<PlatformTierDto> ActivateAsync(Guid id, CancellationToken ct = default)
    {
        var entity = await LoadOrThrowAsync(id, ct);
        if (!entity.IsActive)
        {
            entity.IsActive = true;
            await _db.SaveChangesAsync(ct);

            await _audit.LogAsync(
                entityType: nameof(SubscriptionTier),
                entityId: entity.Id.ToString(),
                action: AuditAction.BusinessEvent,
                code: "platform.tiers.activate",
                ct: ct);
        }
        return await ToDtoWithCountAsync(entity, ct);
    }

    public async Task<PlatformTierDto> DeactivateAsync(Guid id, CancellationToken ct = default)
    {
        var entity = await LoadOrThrowAsync(id, ct);
        if (entity.IsActive)
        {
            entity.IsActive = false;
            await _db.SaveChangesAsync(ct);

            await _audit.LogAsync(
                entityType: nameof(SubscriptionTier),
                entityId: entity.Id.ToString(),
                action: AuditAction.BusinessEvent,
                code: "platform.tiers.deactivate",
                ct: ct);
        }
        return await ToDtoWithCountAsync(entity, ct);
        // Existing SchoolSubscriptions referencing this tier keep functioning;
        // they just can't be created or migrated to it any more (the create /
        // change-tier flows already reject inactive tiers — see
        // PlatformSubscriptionsService).
    }

    private static string TierAuditPayload(SubscriptionTier t) =>
        JsonSerializer.Serialize(new
        {
            slug = t.Slug,
            name = t.Name,
            monthlyPriceKes = t.MonthlyPriceKes,
            features = t.Features,
            sortOrder = t.SortOrder,
            isActive = t.IsActive,
            maxStudents = t.MaxStudents,
            maxStaff = t.MaxStaff
        });

    public IReadOnlyList<FeatureCatalogEntryDto> ListFeatureCatalog() =>
        SomaFeatureRegistry.All
            .Select(code => new FeatureCatalogEntryDto(code, HumaniseFeatureCode(code)))
            .ToList();

    // "feature:bulk_sms" → "Bulk SMS". Cheap, deterministic, avoids a parallel
    // i18n table. Special-cases the all-caps acronyms we actually ship.
    private static readonly IReadOnlyDictionary<string, string> AcronymOverrides =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["sms"] = "SMS",
            ["id"] = "ID",
            ["whatsapp"] = "WhatsApp",
        };

    private static string HumaniseFeatureCode(string code)
    {
        var stripped = code.StartsWith("feature:", StringComparison.OrdinalIgnoreCase)
            ? code["feature:".Length..]
            : code;

        return string.Join(
            ' ',
            stripped
                .Split(['_', '-'], StringSplitOptions.RemoveEmptyEntries)
                .Select(part => AcronymOverrides.TryGetValue(part, out var upper)
                    ? upper
                    : char.ToUpperInvariant(part[0]) + part[1..].ToLowerInvariant()));
    }

    private async Task<SubscriptionTier> LoadOrThrowAsync(Guid id, CancellationToken ct) =>
        await _db.SubscriptionTiers.FirstOrDefaultAsync(t => t.Id == id, ct)
            ?? throw new NotFoundException("tier_not_found", $"Subscription tier '{id}' was not found.");

    private static IReadOnlyList<string> NormalizeFeatures(IReadOnlyList<string> features) =>
        features
            .Select(f => f.Trim())
            .Where(f => f.Length > 0)
            .ToList();

    private async Task<Dictionary<Guid, int>> LoadSchoolsCountsAsync(
        IEnumerable<Guid> tierIds,
        CancellationToken ct)
    {
        var ids = tierIds.ToList();
        if (ids.Count == 0)
        {
            return [];
        }
        return await _db.SchoolSubscriptions
            .Where(s => ids.Contains(s.TierId) && AttachedStatuses.Contains(s.Status))
            .GroupBy(s => s.TierId)
            .Select(g => new { TierId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.TierId, x => x.Count, ct);
    }

    private async Task<PlatformTierDto> ToDtoWithCountAsync(SubscriptionTier t, CancellationToken ct)
    {
        var counts = await LoadSchoolsCountsAsync([t.Id], ct);
        return ToDto(t, counts);
    }

    private static PlatformTierDto ToDto(SubscriptionTier t, IReadOnlyDictionary<Guid, int> counts) =>
        new(t.Id, t.Slug, t.Name, t.MonthlyPriceKes, t.Features, t.SortOrder, t.IsActive,
            t.MaxStudents, t.MaxStaff,
            counts.TryGetValue(t.Id, out var c) ? c : 0);
}
