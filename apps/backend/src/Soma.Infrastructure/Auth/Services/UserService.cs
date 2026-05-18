using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Soma.Common.Abstractions;
using Soma.Common.Dtos;
using Soma.Common.Email;
using Soma.Common.Exceptions;
using Soma.Infrastructure.Persistence;
using Soma.Modules.Audit.Entities;
using Soma.Modules.Audit.Services;
using Soma.Modules.Identity.Dtos.Users;
using Soma.Modules.Identity.Entities;
using Soma.Modules.Identity.Services;

namespace Soma.Infrastructure.Auth.Services;

public sealed class UserService : IUserService
{
    private static readonly TimeSpan InvitationLifetime = TimeSpan.FromDays(7);

    private readonly SomaDbContext _db;
    private readonly ICurrentSchool _currentSchool;
    private readonly IClock _clock;
    private readonly IPasswordHasher<User> _hasher;
    private readonly IEmailSender _email;
    private readonly IAuditService _audit;
    private readonly ITierCapacityService _capacity;

    public UserService(
        SomaDbContext db,
        ICurrentSchool currentSchool,
        IClock clock,
        IPasswordHasher<User> hasher,
        IEmailSender email,
        IAuditService audit,
        ITierCapacityService capacity)
    {
        _db = db;
        _currentSchool = currentSchool;
        _clock = clock;
        _hasher = hasher;
        _email = email;
        _audit = audit;
        _capacity = capacity;
    }

    public async Task<PaginatedResponse<UserListItemDto>> ListAsync(PaginationDto pagination, string? search, CancellationToken ct = default)
    {
        EnsureTenant();
        var schoolId = _currentSchool.Id;

        var query =
            from m in _db.SchoolMemberships
            where m.SchoolId == schoolId
            join u in _db.Users.IgnoreQueryFilters() on m.UserId equals u.Id
            join r in _db.Roles.IgnoreQueryFilters() on m.RoleId equals r.Id
            where u.DeletedAt == null
            select new { m, u, r };

        if (!string.IsNullOrWhiteSpace(search))
        {
            var pattern = $"%{search.Trim()}%";
            query = query.Where(x =>
                EF.Functions.ILike(x.u.Email, pattern)
                || EF.Functions.ILike(x.u.FirstName, pattern)
                || EF.Functions.ILike(x.u.LastName, pattern));
        }

        var page = Math.Max(1, pagination.Page);
        var size = Math.Clamp(pagination.PageSize, 1, 200);
        var total = await query.CountAsync(ct);

        var items = await query
            .OrderBy(x => x.u.LastName).ThenBy(x => x.u.FirstName)
            .Skip((page - 1) * size).Take(size)
            .Select(x => new UserListItemDto(
                x.u.Id,
                x.u.Email,
                x.u.FirstName,
                x.u.LastName,
                x.u.Status,
                x.r.Slug,
                x.m.Status))
            .ToListAsync(ct);

        return new PaginatedResponse<UserListItemDto>(items, page, size, total);
    }

    public async Task<UserResponseDto?> GetAsync(Guid userId, CancellationToken ct = default)
    {
        EnsureTenant();
        var schoolId = _currentSchool.Id;
        var row = await (
            from m in _db.SchoolMemberships
            where m.SchoolId == schoolId && m.UserId == userId
            join u in _db.Users.IgnoreQueryFilters() on m.UserId equals u.Id
            join r in _db.Roles.IgnoreQueryFilters() on m.RoleId equals r.Id
            where u.DeletedAt == null
            select new UserResponseDto(
                u.Id, u.Email, u.FirstName, u.LastName, u.Phone, u.Status, u.EmailVerifiedAt,
                r.Slug, r.Id, m.Id, m.Status))
            .FirstOrDefaultAsync(ct);
        return row;
    }

    public async Task<InviteUserResponseDto> InviteAsync(InviteUserDto request, CancellationToken ct = default)
    {
        EnsureTenant();
        var role = await ResolveRoleAsync(request.RoleSlug, ct);

        var schoolId = _currentSchool.Id;

        // Fail-fast capacity check: parent/student invites bypass; staff invites
        // are blocked at the cap so operators don't waste a slot in the
        // invitations table on a seat they can't fill. Acceptance time has a
        // second check for defense-in-depth.
        await _capacity.EnsureCanAddStaffForRoleAsync(schoolId, request.RoleSlug, ct);

        var existing = await (
            from m in _db.SchoolMemberships.IgnoreQueryFilters()
            join u in _db.Users.IgnoreQueryFilters() on m.UserId equals u.Id
            where m.SchoolId == schoolId
                  && u.Email == request.Email
                  && m.DeletedAt == null
            select m.Id).AnyAsync(ct);
        if (existing)
        {
            throw new ConflictException("A user with that email already belongs to this school.");
        }

        var rawToken = GenerateToken();
        var now = _clock.UtcNow;

        var invitation = new Invitation
        {
            Id = Guid.CreateVersion7(),
            SchoolId = schoolId,
            Email = request.Email,
            RoleId = role.Id,
            TokenHash = HashToken(rawToken),
            ExpiresAt = now.Add(InvitationLifetime),
            Status = InvitationStatus.Pending,
        };
        _db.Set<Invitation>().Add(invitation);
        await _db.SaveChangesAsync(ct);

        await _email.SendAsync(new EmailMessage(
            ToEmail: request.Email,
            ToName: $"{request.FirstName} {request.LastName}",
            Subject: $"You are invited to {_currentSchool.Name}",
            Body: $"Accept your invitation: token={rawToken} (expires {invitation.ExpiresAt:u})"),
            ct);

        await _audit.LogAsync(
            entityType: nameof(Invitation),
            entityId: invitation.Id.ToString(),
            action: AuditAction.BusinessEvent,
            code: "user.invited",
            ct: ct);

        return new InviteUserResponseDto(
            invitation.Id,
            invitation.Email,
            invitation.ExpiresAt,
            AcceptUrl: $"/auth/accept-invite?token={rawToken}");
    }

    public async Task<UserResponseDto> UpdateAsync(Guid userId, UpdateUserDto request, CancellationToken ct = default)
    {
        EnsureTenant();
        var user = await LoadMemberUserAsync(userId, ct);
        user.FirstName = request.FirstName;
        user.LastName = request.LastName;
        user.Phone = request.Phone;
        await _db.SaveChangesAsync(ct);
        return (await GetAsync(userId, ct))!;
    }

    public async Task<UserResponseDto> AssignRoleAsync(Guid userId, AssignRoleDto request, CancellationToken ct = default)
    {
        EnsureTenant();
        var schoolId = _currentSchool.Id;
        var membership = await _db.SchoolMemberships
            .FirstOrDefaultAsync(m => m.SchoolId == schoolId && m.UserId == userId, ct)
            ?? throw new NotFoundException("user_not_found", "User not found in this school.");

        var role = await ResolveRoleAsync(request.RoleSlug, ct);
        membership.RoleId = role.Id;
        await _db.SaveChangesAsync(ct);
        return (await GetAsync(userId, ct))!;
    }

    public async Task DeactivateAsync(Guid userId, CancellationToken ct = default)
    {
        EnsureTenant();
        var membership = await _db.SchoolMemberships
            .FirstOrDefaultAsync(m => m.UserId == userId, ct)
            ?? throw new NotFoundException("user_not_found", "User not found in this school.");

        membership.Status = SchoolMembershipStatus.Inactive;
        _db.SchoolMemberships.Remove(membership); // soft-delete via interceptor
        await _db.SaveChangesAsync(ct);
    }

    private async Task<User> LoadMemberUserAsync(Guid userId, CancellationToken ct)
    {
        var schoolId = _currentSchool.Id;
        var user = await (
            from m in _db.SchoolMemberships
            join u in _db.Users.IgnoreQueryFilters() on m.UserId equals u.Id
            where m.SchoolId == schoolId && m.UserId == userId && u.DeletedAt == null
            select u).FirstOrDefaultAsync(ct);
        return user ?? throw new NotFoundException("user_not_found", "User not found in this school.");
    }

    private async Task<Role> ResolveRoleAsync(string slug, CancellationToken ct)
    {
        var schoolId = _currentSchool.Id;
        return await _db.Roles
            .IgnoreQueryFilters()
            .Where(r => r.Slug == slug && (r.SchoolId == null || r.SchoolId == schoolId))
            .OrderBy(r => r.SchoolId == null ? 1 : 0) // school-scoped role wins over system role
            .FirstOrDefaultAsync(ct)
            ?? throw new NotFoundException("role_not_found", $"Role '{slug}' does not exist.");
    }

    private void EnsureTenant()
    {
        if (!_currentSchool.IsResolved)
        {
            throw new DomainException("no_tenant", "No school is in scope for this request.");
        }
    }

    private static string GenerateToken()
    {
        var bytes = RandomNumberGenerator.GetBytes(32);
        return Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
    }

    private static string HashToken(string raw) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(raw)));
}
