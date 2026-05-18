using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Soma.Common.Abstractions;
using Soma.Common.Utils;
using Soma.Modules.Audit.Entities;

namespace Soma.Infrastructure.Persistence.Interceptors;

// Captures before/after snapshots of mutations to ITenantScoped entities into
// the audit_logs table on every SaveChanges. Snapshots are sanitised via
// Sanitiser before serialisation so PII fields (passwords, tokens, IDs) are
// redacted before persistence.
public sealed class AuditLogInterceptor : SaveChangesInterceptor
{
    // Properties that must never end up in a stored snapshot.
    private static readonly HashSet<string> RedactedProperties = new(StringComparer.OrdinalIgnoreCase)
    {
        "PasswordHash",
        "TokenHash",
        "Token",
        "Secret",
        "NationalId",
    };

    private readonly ICurrentSchool _currentSchool;
    private readonly ICurrentUser _user;
    private readonly IClock _clock;
    private readonly IHttpContextAccessor _http;

    public AuditLogInterceptor(
        ICurrentSchool currentSchool,
        ICurrentUser user,
        IClock clock,
        IHttpContextAccessor http)
    {
        _currentSchool = currentSchool;
        _user = user;
        _clock = clock;
        _http = http;
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        StageAuditRows(eventData.Context);
        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    public override InterceptionResult<int> SavingChanges(
        DbContextEventData eventData,
        InterceptionResult<int> result)
    {
        StageAuditRows(eventData.Context);
        return base.SavingChanges(eventData, result);
    }

    private void StageAuditRows(DbContext? context)
    {
        if (context is null || !_currentSchool.IsResolved)
        {
            return;
        }

        var now = _clock.UtcNow;
        var userId = _user.IsAuthenticated ? _user.Id : (Guid?)null;
        var actorEmail = _user.IsAuthenticated ? _user.Email : null;
        var actorRole = _user.IsAuthenticated ? _user.RoleSlug : null;
        var correlationId = _http.HttpContext?.Items["CorrelationId"]?.ToString();

        // Capture the tracked entries first; adding AuditLog rows mutates the
        // ChangeTracker, so iterate a snapshot.
        var entries = context.ChangeTracker
            .Entries<ITenantScoped>()
            .Where(e => e.State is EntityState.Added or EntityState.Modified or EntityState.Deleted
                        && e.Entity is not AuditLog)
            .ToList();

        foreach (var entry in entries)
        {
            var (action, before, after) = ResolveDiff(entry);
            context.Add(new AuditLog
            {
                Id = Guid.CreateVersion7(),
                SchoolId = _currentSchool.Id,
                UserId = userId,
                ActorEmail = actorEmail,
                ActorRole = actorRole,
                Action = action,
                EntityType = entry.Entity.GetType().Name,
                EntityId = entry.Properties.FirstOrDefault(p => p.Metadata.IsPrimaryKey())?.CurrentValue?.ToString() ?? "",
                BeforeJson = before,
                AfterJson = after,
                CorrelationId = correlationId,
                CreatedAt = now,
            });
        }
    }

    private static (AuditAction Action, string? Before, string? After) ResolveDiff(EntityEntry entry)
    {
        return entry.State switch
        {
            EntityState.Added => (AuditAction.Created, null, Serialise(SnapshotCurrent(entry))),
            EntityState.Deleted => (AuditAction.Deleted, Serialise(SnapshotOriginal(entry)), null),
            EntityState.Modified when IsSoftDelete(entry) =>
                (AuditAction.SoftDeleted, Serialise(SnapshotOriginal(entry)), Serialise(SnapshotCurrent(entry))),
            _ => (AuditAction.Updated, Serialise(SnapshotOriginal(entry)), Serialise(SnapshotCurrent(entry))),
        };
    }

    private static bool IsSoftDelete(EntityEntry entry)
    {
        if (entry.Entity is not ISoftDeletable)
        {
            return false;
        }
        var deletedAtProp = entry.Properties.FirstOrDefault(p => p.Metadata.Name == nameof(ISoftDeletable.DeletedAt));
        return deletedAtProp is not null && deletedAtProp.IsModified && deletedAtProp.CurrentValue is not null;
    }

    private static Dictionary<string, object?> SnapshotCurrent(EntityEntry entry) =>
        entry.Properties
            .Where(p => !RedactedProperties.Contains(p.Metadata.Name))
            .ToDictionary(p => p.Metadata.Name, p => SanitiseValue(p.Metadata.Name, p.CurrentValue));

    private static Dictionary<string, object?> SnapshotOriginal(EntityEntry entry) =>
        entry.Properties
            .Where(p => !RedactedProperties.Contains(p.Metadata.Name))
            .ToDictionary(p => p.Metadata.Name, p => SanitiseValue(p.Metadata.Name, p.OriginalValue));

    private static object? SanitiseValue(string propertyName, object? value)
    {
        if (value is string s && Sanitiser.IsLikelyPii(propertyName))
        {
            return Sanitiser.Mask(s);
        }
        return value;
    }

    private static string Serialise(Dictionary<string, object?> snapshot) =>
        JsonSerializer.Serialize(snapshot);
}
