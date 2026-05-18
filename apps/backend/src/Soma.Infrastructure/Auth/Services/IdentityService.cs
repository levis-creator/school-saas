using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Soma.Common.Exceptions;
using Soma.Infrastructure.Auth.Jwt;
using Soma.Infrastructure.Auth.Permissions;
using Soma.Infrastructure.Auth.RefreshTokens;
using Soma.Infrastructure.Persistence;
using Soma.Modules.Audit.Entities;
using Soma.Modules.Audit.Services;
using Soma.Modules.Identity.Dtos.Auth;
using Soma.Modules.Identity.Entities;
using Soma.Modules.Identity.Services;

namespace Soma.Infrastructure.Auth.Services;

public sealed class IdentityService : IIdentityService
{
    private readonly SomaDbContext _db;
    private readonly IPasswordHasher<User> _hasher;
    private readonly IJwtIssuer _jwt;
    private readonly IPermissionResolver _resolver;
    private readonly IRefreshTokenStore _refreshStore;
    private readonly IAuditService _audit;
    private readonly IHttpContextAccessor _http;

    public IdentityService(
        SomaDbContext db,
        IPasswordHasher<User> hasher,
        IJwtIssuer jwt,
        IPermissionResolver resolver,
        IRefreshTokenStore refreshStore,
        IAuditService audit,
        IHttpContextAccessor http)
    {
        _db = db;
        _hasher = hasher;
        _jwt = jwt;
        _resolver = resolver;
        _refreshStore = refreshStore;
        _audit = audit;
        _http = http;
    }

    public async Task<LoginResponseDto> LoginAsync(LoginRequestDto request, Guid schoolId, CancellationToken ct = default)
    {
        if (schoolId == Guid.Empty)
        {
            // No school context resolved (bad subdomain). Skip the audit row —
            // AuditService no-ops without a school anyway, and the request
            // never reached a tenant boundary worth recording.
            throw InvalidCredentials();
        }

        var user = await _db.Users
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(u => u.Email == request.Email && u.DeletedAt == null, ct);

        if (user is null
            || user.Status != UserStatus.Active
            || _hasher.VerifyHashedPassword(user, user.PasswordHash, request.Password) == PasswordVerificationResult.Failed)
        {
            // Single `login.failed` code regardless of which check failed — the
            // log MUST NOT distinguish "user doesn't exist" from "wrong
            // password", otherwise it's a probing oracle.
            await _audit.LogAsync(
                entityType: nameof(User),
                entityId: user?.Id.ToString() ?? Guid.Empty.ToString(),
                action: AuditAction.BusinessEvent,
                code: "login.failed",
                afterJson: BuildLoginContextJson(),
                // Capture the *attempted* email so brute-force sweeps are
                // visible in the trail even when the email doesn't resolve.
                actorEmailOverride: request.Email,
                ct: ct);
            throw InvalidCredentials();
        }

        var newRefresh = await _refreshStore.IssueAsync(user.Id, schoolId, ct);

        // Logged after refresh issue so a successful audit row implies a
        // session actually exists. The user is authoritative — pass overrides
        // because the request isn't carrying a JWT yet.
        await _audit.LogAsync(
            entityType: nameof(User),
            entityId: user.Id.ToString(),
            action: AuditAction.BusinessEvent,
            code: "login.success",
            afterJson: BuildLoginContextJson(),
            actorIdOverride: user.Id,
            actorEmailOverride: user.Email,
            ct: ct);

        return await BuildResponseAsync(user.Id, schoolId, newRefresh, ct);
    }

    // Captures the request context that's useful for security forensics on a
    // login row — client IP and User-Agent. Stored in AfterJson so we don't
    // need a schema change. Returns null when there's no HTTP context (tests
    // calling the service directly).
    private string? BuildLoginContextJson()
    {
        var ctx = _http.HttpContext;
        if (ctx is null)
        {
            return null;
        }
        // Trust the first X-Forwarded-For hop when present (the reverse proxy
        // we deploy behind is the one setting it). Falls back to the direct
        // connection IP for local / non-proxied environments.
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

    public async Task<LoginResponseDto> RefreshAsync(string refreshToken, Guid schoolId, CancellationToken ct = default)
    {
        var validation = await _refreshStore.ValidateAsync(refreshToken, ct)
            ?? throw new DomainException("invalid_refresh_token", "Refresh token is invalid or expired.");

        if (validation.SchoolId != schoolId)
        {
            throw new DomainException("invalid_refresh_token", "Refresh token does not belong to this school.");
        }

        var newRefresh = await _refreshStore.RotateAsync(refreshToken, ct);
        return await BuildResponseAsync(validation.UserId, validation.SchoolId, newRefresh, ct);
    }

    public async Task<LoginResponseDto> SwitchSchoolAsync(Guid userId, Guid targetSchoolId, CancellationToken ct = default)
    {
        await EnsureActiveMembershipAsync(userId, targetSchoolId, ct);
        await _refreshStore.RevokeAllForUserAsync(userId, targetSchoolId, ct);
        var newRefresh = await _refreshStore.IssueAsync(userId, targetSchoolId, ct);
        return await BuildResponseAsync(userId, targetSchoolId, newRefresh, ct);
    }

    public Task LogoutAsync(string refreshToken, CancellationToken ct = default) =>
        _refreshStore.RevokeAsync(refreshToken, ct);

    // Shared issuance pipeline used by login, refresh, and switch-school. Looks
    // up the membership + role, resolves permissions/features, mints a school
    // JWT, and returns the unified response.
    private async Task<LoginResponseDto> BuildResponseAsync(
        Guid userId, Guid schoolId, string refreshToken, CancellationToken ct)
    {
        var membership = await EnsureActiveMembershipAsync(userId, schoolId, ct);

        var role = await _db.Roles
            .IgnoreQueryFilters()
            .FirstAsync(r => r.Id == membership.RoleId, ct);

        var perms = await _resolver.ResolveAsync(userId, schoolId, ct);

        var issued = _jwt.IssueSchoolToken(
            userId, schoolId, role.Id, role.Slug, membership.Id,
            perms.Permissions, perms.Features, perms.Scope);

        return new LoginResponseDto(
            issued.Token, refreshToken, issued.ExpiresAt, role.Slug,
            perms.Permissions, perms.Features);
    }

    private async Task<SchoolMembership> EnsureActiveMembershipAsync(Guid userId, Guid schoolId, CancellationToken ct) =>
        await _db.SchoolMemberships
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(m => m.UserId == userId
                                       && m.SchoolId == schoolId
                                       && m.Status == SchoolMembershipStatus.Active
                                       && m.DeletedAt == null,
                                  ct)
            ?? throw new DomainException("no_membership", "User has no active membership for this school.");

    private static DomainException InvalidCredentials() =>
        new("invalid_credentials", "Invalid email or password.");
}
