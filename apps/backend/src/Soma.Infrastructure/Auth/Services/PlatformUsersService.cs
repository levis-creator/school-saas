using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Soma.Common.Abstractions;
using Soma.Common.Dtos;
using Soma.Common.Exceptions;
using Soma.Infrastructure.Persistence;
using Soma.Modules.Audit.Entities;
using Soma.Modules.Audit.Services;
using Soma.Modules.Identity.Dtos.PlatformUsers;
using Soma.Modules.Identity.Entities;
using Soma.Modules.Identity.Services;

namespace Soma.Infrastructure.Auth.Services;

// Uses PlatformDbContext (BYPASSRLS) because platform_users live outside any
// tenant scope. The acting caller's identity is passed in by the controller so
// the service can enforce caller-relative guards (no self-deactivate, no
// removing the last active super_admin) without touching HttpContext.
public sealed class PlatformUsersService : IPlatformUsersService
{
    private const string SuperAdminSlug = "super_admin";

    private readonly PlatformDbContext _db;
    private readonly IClock _clock;
    private readonly IPasswordHasher<PlatformUser> _hasher;
    private readonly IAuditService _audit;

    public PlatformUsersService(
        PlatformDbContext db,
        IClock clock,
        IPasswordHasher<PlatformUser> hasher,
        IAuditService audit)
    {
        _db = db;
        _clock = clock;
        _hasher = hasher;
        _audit = audit;
    }

    public async Task<PaginatedResponse<PlatformUserListItemDto>> ListAsync(
        PaginationDto pagination,
        string? search,
        CancellationToken ct = default)
    {
        var query =
            from u in _db.PlatformUsers
            join r in _db.PlatformRoles on u.RoleId equals r.Id
            where u.DeletedAt == null
            select new { u, r };

        if (!string.IsNullOrWhiteSpace(search))
        {
            var pattern = $"%{search.Trim()}%";
            query = query.Where(x =>
                EF.Functions.ILike(x.u.Email, pattern)
                || EF.Functions.ILike(x.u.FirstName, pattern)
                || EF.Functions.ILike(x.u.LastName, pattern));
        }

        var total = await query.CountAsync(ct);

        var items = await query
            .OrderBy(x => x.u.LastName).ThenBy(x => x.u.FirstName)
            .Skip(pagination.Skip).Take(pagination.Take)
            .Select(x => new PlatformUserListItemDto(
                x.u.Id,
                x.u.Email,
                x.u.FirstName,
                x.u.LastName,
                x.r.Slug,
                x.u.Status,
                x.u.CreatedAt))
            .ToListAsync(ct);

        return new PaginatedResponse<PlatformUserListItemDto>(
            items, pagination.Page, pagination.Take, total);
    }

    public async Task<PlatformUserResponseDto> CreateAsync(
        CreatePlatformUserDto request,
        Guid actingUserId,
        CancellationToken ct = default)
    {
        var role = await _db.PlatformRoles.FirstOrDefaultAsync(r => r.Slug == request.RoleSlug, ct)
            ?? throw new NotFoundException("role_not_found", $"Platform role '{request.RoleSlug}' does not exist.");

        var emailTaken = await _db.PlatformUsers
            .AnyAsync(u => u.Email == request.Email && u.DeletedAt == null, ct);
        if (emailTaken)
        {
            throw new ConflictException("A platform user with that email already exists.");
        }

        var user = new PlatformUser
        {
            Id = Guid.CreateVersion7(),
            Email = request.Email,
            FirstName = request.FirstName,
            LastName = request.LastName,
            RoleId = role.Id,
            Status = UserStatus.Active,
            CreatedAt = _clock.UtcNow,
            PasswordHash = "placeholder"
        };
        user.PasswordHash = _hasher.HashPassword(user, request.Password);

        _db.PlatformUsers.Add(user);
        await _db.SaveChangesAsync(ct);

        await _audit.LogAsync(
            entityType: nameof(PlatformUser),
            entityId: user.Id.ToString(),
            action: AuditAction.BusinessEvent,
            code: "platform_user.created",
            ct: ct);

        return new PlatformUserResponseDto(
            user.Id, user.Email, user.FirstName, user.LastName,
            role.Slug, user.Status, user.CreatedAt);
    }

    public async Task DeactivateAsync(Guid platformUserId, Guid actingUserId, CancellationToken ct = default)
    {
        if (platformUserId == actingUserId)
        {
            throw new ConflictException("You cannot deactivate your own platform account.");
        }

        var target = await _db.PlatformUsers
            .FirstOrDefaultAsync(u => u.Id == platformUserId && u.DeletedAt == null, ct)
            ?? throw new NotFoundException("platform_user_not_found", "Platform user not found.");

        var role = await _db.PlatformRoles.FirstAsync(r => r.Id == target.RoleId, ct);

        // Belt-and-braces: refuse to remove the last active super_admin so the
        // system can't lock itself out of administration.
        if (role.Slug == SuperAdminSlug)
        {
            var remainingSuperAdmins = await (
                from u in _db.PlatformUsers
                join r in _db.PlatformRoles on u.RoleId equals r.Id
                where r.Slug == SuperAdminSlug
                      && u.DeletedAt == null
                      && u.Status == UserStatus.Active
                      && u.Id != target.Id
                select u.Id).CountAsync(ct);
            if (remainingSuperAdmins == 0)
            {
                throw new ConflictException("Cannot deactivate the last active super_admin.");
            }
        }

        target.Status = UserStatus.Disabled;
        _db.PlatformUsers.Remove(target); // soft-delete via interceptor
        await _db.SaveChangesAsync(ct);

        await _audit.LogAsync(
            entityType: nameof(PlatformUser),
            entityId: target.Id.ToString(),
            action: AuditAction.BusinessEvent,
            code: "platform_user.deactivated",
            ct: ct);
    }
}
