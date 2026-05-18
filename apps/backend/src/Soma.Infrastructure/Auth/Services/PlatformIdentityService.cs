using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Soma.Common.Abstractions;
using Soma.Common.Exceptions;
using Soma.Infrastructure.Auth.Jwt;
using Soma.Infrastructure.Persistence;
using Soma.Modules.Audit.Entities;
using Soma.Modules.Identity.Dtos.Auth;
using Soma.Modules.Identity.Entities;
using Soma.Modules.Identity.Services;

namespace Soma.Infrastructure.Auth.Services;

public sealed class PlatformIdentityService : IPlatformIdentityService
{
    private readonly PlatformDbContext _db;
    private readonly IPasswordHasher<PlatformUser> _hasher;
    private readonly IJwtIssuer _jwt;
    private readonly IPlatformRolesService _roles;
    private readonly IClock _clock;
    private readonly IHttpContextAccessor _http;

    public PlatformIdentityService(
        PlatformDbContext db,
        IPasswordHasher<PlatformUser> hasher,
        IJwtIssuer jwt,
        IPlatformRolesService roles,
        IClock clock,
        IHttpContextAccessor http)
    {
        _db = db;
        _hasher = hasher;
        _jwt = jwt;
        _roles = roles;
        _clock = clock;
        _http = http;
    }

    public async Task<LoginResponseDto> LoginAsync(LoginRequestDto request, CancellationToken ct = default)
    {
        var user = await _db.PlatformUsers.FirstOrDefaultAsync(u => u.Email == request.Email && u.DeletedAt == null, ct);

        if (user is null
            || user.Status != UserStatus.Active
            || _hasher.VerifyHashedPassword(user, user.PasswordHash, request.Password) == PasswordVerificationResult.Failed)
        {
            // Single `login.failed` code regardless of which check failed — must
            // not distinguish "user doesn't exist" from "wrong password" or the
            // log becomes an account-existence oracle. UserId stays null when
            // the email didn't resolve; the attempted email is still recorded.
            await WriteLoginAuditAsync(
                code: "login.failed",
                userId: user?.Id,
                actorEmail: request.Email,
                actorRole: null,
                ct);
            throw new DomainException("invalid_credentials", "Invalid email or password.");
        }

        var role = await _db.PlatformRoles.FirstAsync(r => r.Id == user.RoleId, ct);

        // Effective set = role permissions ∪ user grants − user denies.
        // super_admin always resolves to the full registry — see PlatformRolesService.
        var permissions = await _roles.ResolveEffectivePermissionsAsync(user.Id, role.Slug, ct);

        var issued = _jwt.IssuePlatformToken(user.Id, role.Id, role.Slug, permissions);

        // Audit AFTER the JWT mints — a row with `login.success` means a token
        // was actually issued, not just that the password check passed.
        await WriteLoginAuditAsync(
            code: "login.success",
            userId: user.Id,
            actorEmail: user.Email,
            actorRole: role.Slug,
            ct);

        // Platform tokens are 15-min, non-refreshable per §6 — operators
        // re-authenticate on expiry rather than carrying a long-lived refresh
        // token, which limits blast radius on credential compromise.
        return new LoginResponseDto(
            issued.Token,
            RefreshToken: string.Empty,
            issued.ExpiresAt,
            role.Slug,
            permissions,
            Features: []);
    }

    // Writes a platform-scope audit row (SchoolId = null) via PlatformDbContext
    // — that connection has BYPASSRLS so it can insert without a tenant session.
    // The tenant-side IAuditService can't help here because it short-circuits
    // when no school is in scope.
    private async Task WriteLoginAuditAsync(
        string code,
        Guid? userId,
        string actorEmail,
        string? actorRole,
        CancellationToken ct)
    {
        _db.AuditLogs.Add(new AuditLog
        {
            Id = Guid.CreateVersion7(),
            SchoolId = null,
            UserId = userId,
            ActorEmail = actorEmail,
            ActorRole = actorRole,
            Action = AuditAction.BusinessEvent,
            EntityType = nameof(PlatformUser),
            EntityId = userId?.ToString() ?? Guid.Empty.ToString(),
            Code = code,
            AfterJson = BuildLoginContextJson(),
            CorrelationId = _http.HttpContext?.Items["CorrelationId"]?.ToString(),
            CreatedAt = _clock.UtcNow,
        });
        await _db.SaveChangesAsync(ct);
    }

    // Mirrors the helper in IdentityService — pulls IP (X-Forwarded-For first
    // hop, else direct connection) and User-Agent into AfterJson so security
    // forensics doesn't need a schema change.
    private string? BuildLoginContextJson()
    {
        var ctx = _http.HttpContext;
        if (ctx is null)
        {
            return null;
        }
        var forwarded = ctx.Request.Headers["X-Forwarded-For"].FirstOrDefault();
        var ip = !string.IsNullOrWhiteSpace(forwarded)
            ? forwarded.Split(',')[0].Trim()
            : ctx.Connection.RemoteIpAddress?.ToString();
        var userAgent = ctx.Request.Headers.UserAgent.ToString();
        return System.Text.Json.JsonSerializer.Serialize(new
        {
            ip,
            user_agent = string.IsNullOrEmpty(userAgent) ? null : userAgent,
        });
    }
}
