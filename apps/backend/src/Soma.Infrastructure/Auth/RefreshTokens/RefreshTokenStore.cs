using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Soma.Common.Abstractions;
using Soma.Infrastructure.Auth.Jwt;
using Soma.Infrastructure.Persistence;
using Soma.Modules.Identity.Entities;

namespace Soma.Infrastructure.Auth.RefreshTokens;

public sealed class RefreshTokenStore : IRefreshTokenStore
{
    private readonly SomaDbContext _db;
    private readonly IClock _clock;
    private readonly JwtSettings _settings;

    public RefreshTokenStore(SomaDbContext db, IClock clock, IOptions<JwtSettings> settings)
    {
        _db = db;
        _clock = clock;
        _settings = settings.Value;
    }

    public async Task<string> IssueAsync(Guid userId, Guid schoolId, CancellationToken ct = default)
    {
        var raw = GenerateRaw();
        _db.RefreshTokens.Add(BuildRow(userId, schoolId, raw));
        await _db.SaveChangesAsync(ct);
        return raw;
    }

    public async Task<RefreshTokenValidation?> ValidateAsync(string rawToken, CancellationToken ct = default)
    {
        var row = await FindByHashAsync(Hash(rawToken), ct);

        if (row is null || row.RevokedAt is not null || row.ExpiresAt <= _clock.UtcNow)
        {
            return null;
        }
        return new RefreshTokenValidation(row.Id, row.UserId, row.SchoolId, row.ExpiresAt);
    }

    public async Task RevokeAsync(string rawToken, CancellationToken ct = default)
    {
        var row = await FindByHashAsync(Hash(rawToken), ct);
        if (row is null || row.RevokedAt is not null)
        {
            return;
        }
        row.RevokedAt = _clock.UtcNow;
        await _db.SaveChangesAsync(ct);
    }

    public async Task<string> RotateAsync(string oldRawToken, CancellationToken ct = default)
    {
        var row = await FindByHashAsync(Hash(oldRawToken), ct)
            ?? throw new InvalidOperationException("Refresh token not found.");

        if (row.RevokedAt is not null || row.ExpiresAt <= _clock.UtcNow)
        {
            throw new InvalidOperationException("Refresh token already revoked or expired.");
        }

        var newRaw = GenerateRaw();
        var newRow = BuildRow(row.UserId, row.SchoolId, newRaw);
        _db.RefreshTokens.Add(newRow);

        row.RevokedAt = _clock.UtcNow;
        row.ReplacedByTokenId = newRow.Id;
        await _db.SaveChangesAsync(ct);
        return newRaw;
    }

    public async Task RevokeAllForUserAsync(Guid userId, Guid schoolId, CancellationToken ct = default)
    {
        var now = _clock.UtcNow;
        await _db.RefreshTokens
            .IgnoreQueryFilters()
            .Where(t => t.UserId == userId && t.SchoolId == schoolId && t.RevokedAt == null)
            .ExecuteUpdateAsync(u => u.SetProperty(t => t.RevokedAt, now), ct);
    }

    private Task<RefreshToken?> FindByHashAsync(string hash, CancellationToken ct) =>
        _db.RefreshTokens.IgnoreQueryFilters().FirstOrDefaultAsync(t => t.TokenHash == hash, ct);

    private RefreshToken BuildRow(Guid userId, Guid schoolId, string rawToken)
    {
        var now = _clock.UtcNow;
        return new RefreshToken
        {
            Id = Guid.CreateVersion7(),
            SchoolId = schoolId,
            UserId = userId,
            TokenHash = Hash(rawToken),
            IssuedAt = now,
            ExpiresAt = now.AddDays(_settings.School.RefreshLifetimeDays),
        };
    }

    private static string GenerateRaw()
    {
        var bytes = RandomNumberGenerator.GetBytes(32);
        return Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
    }

    private static string Hash(string raw) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(raw)));
}
