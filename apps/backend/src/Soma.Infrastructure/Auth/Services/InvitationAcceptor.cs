using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Soma.Common.Abstractions;
using Soma.Common.Exceptions;
using Soma.Infrastructure.Auth.Jwt;
using Soma.Infrastructure.Auth.Permissions;
using Soma.Infrastructure.Auth.RefreshTokens;
using Soma.Infrastructure.Persistence;
using Soma.Modules.Identity.Dtos.Auth;
using Soma.Modules.Identity.Entities;
using Soma.Modules.Identity.Services;

namespace Soma.Infrastructure.Auth.Services;

public sealed class InvitationAcceptor : IInvitationAcceptor
{
    private readonly SomaDbContext _db;
    private readonly IClock _clock;
    private readonly IPasswordHasher<User> _hasher;
    private readonly IJwtIssuer _jwt;
    private readonly IPermissionResolver _resolver;
    private readonly IRefreshTokenStore _refreshStore;
    private readonly ITierCapacityService _capacity;

    public InvitationAcceptor(
        SomaDbContext db,
        IClock clock,
        IPasswordHasher<User> hasher,
        IJwtIssuer jwt,
        IPermissionResolver resolver,
        IRefreshTokenStore refreshStore,
        ITierCapacityService capacity)
    {
        _db = db;
        _clock = clock;
        _hasher = hasher;
        _jwt = jwt;
        _resolver = resolver;
        _refreshStore = refreshStore;
        _capacity = capacity;
    }

    public async Task<LoginResponseDto> AcceptAsync(AcceptInviteDto request, Guid schoolId, CancellationToken ct = default)
    {
        var tokenHash = HashToken(request.Token);
        var invitation = await _db.Set<Invitation>()
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(i => i.TokenHash == tokenHash && i.SchoolId == schoolId, ct)
            ?? throw new DomainException("invalid_invitation", "Invitation token is invalid.");

        if (invitation.Status != InvitationStatus.Pending || invitation.ExpiresAt <= _clock.UtcNow)
        {
            throw new DomainException("invitation_expired", "Invitation is no longer valid.");
        }

        var existingUser = await _db.Users
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(u => u.Email == invitation.Email && u.DeletedAt == null, ct);

        var user = existingUser ?? new User
        {
            Id = Guid.CreateVersion7(),
            Email = invitation.Email,
            FirstName = "",
            LastName = "",
            Status = UserStatus.Active,
            EmailVerifiedAt = _clock.UtcNow,
            PasswordHash = "placeholder",
        };
        user.PasswordHash = _hasher.HashPassword(user, request.Password);
        user.Status = UserStatus.Active;
        if (existingUser is null)
        {
            _db.Users.Add(user);
        }

        var existingMembership = await _db.SchoolMemberships
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(m => m.SchoolId == schoolId && m.UserId == user.Id, ct);

        // Defense-in-depth: re-check the cap at acceptance time. Two pending
        // invitations could be accepted simultaneously after passing the
        // invite-time check. Resolves the invitation's role to know whether
        // the seat counts (parent/student invites bypass).
        var inviteRole = await _db.Roles
            .IgnoreQueryFilters()
            .FirstAsync(r => r.Id == invitation.RoleId, ct);
        // Gate when this acceptance would actually flip a seat to Active:
        // either a brand-new membership, or reactivating an inactive one.
        // No-op when the membership is already Active (rare; happens when
        // someone was added directly between invite and accept).
        if (existingMembership is null || existingMembership.Status != SchoolMembershipStatus.Active)
        {
            await _capacity.EnsureCanAddStaffForRoleAsync(schoolId, inviteRole.Slug, ct);
        }

        if (existingMembership is null)
        {
            _db.SchoolMemberships.Add(new SchoolMembership
            {
                Id = Guid.CreateVersion7(),
                SchoolId = schoolId,
                UserId = user.Id,
                RoleId = invitation.RoleId,
                Status = SchoolMembershipStatus.Active,
            });
        }
        else
        {
            existingMembership.RoleId = invitation.RoleId;
            existingMembership.Status = SchoolMembershipStatus.Active;
            existingMembership.DeletedAt = null;
            existingMembership.DeletedBy = null;
        }

        invitation.Status = InvitationStatus.Accepted;
        invitation.AcceptedAt = _clock.UtcNow;
        invitation.AcceptedByUserId = user.Id;

        await _db.SaveChangesAsync(ct);

        // Reload membership to get its ID for the JWT.
        var membership = await _db.SchoolMemberships
            .IgnoreQueryFilters()
            .FirstAsync(m => m.SchoolId == schoolId && m.UserId == user.Id, ct);
        var role = await _db.Roles
            .IgnoreQueryFilters()
            .FirstAsync(r => r.Id == invitation.RoleId, ct);

        var perms = await _resolver.ResolveAsync(user.Id, schoolId, ct);
        var issued = _jwt.IssueSchoolToken(user.Id, schoolId, role.Id, role.Slug, membership.Id,
            perms.Permissions, perms.Features, perms.Scope);
        var refresh = await _refreshStore.IssueAsync(user.Id, schoolId, ct);

        return new LoginResponseDto(
            issued.Token, refresh, issued.ExpiresAt, role.Slug,
            perms.Permissions, perms.Features);
    }

    private static string HashToken(string raw) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(raw)));
}
