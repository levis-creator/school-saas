using System.Text.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Soma.Common.Abstractions;
using Soma.Common.Email;
using Soma.Common.Exceptions;
using Soma.Common.Subdomains;
using Soma.Infrastructure.Persistence;
using Soma.Modules.Audit.Entities;
using Soma.Modules.Audit.Services;
using Soma.Modules.Identity.Dtos.Public;
using Soma.Modules.Identity.Entities;
using Soma.Modules.Identity.Services;
using Soma.Modules.Platform.Dtos;
using Soma.Modules.Platform.Services;

namespace Soma.Infrastructure.Platform;

// Operates against PlatformDbContext (BYPASSRLS) so platform admins see every
// school regardless of the current tenant.
public sealed class PlatformSchoolsService : IPlatformSchoolsService
{
    private static readonly TimeSpan InviteLifetime = TimeSpan.FromDays(7);
    private static readonly TimeSpan TrialLifetime = TimeSpan.FromDays(30);

    private readonly PlatformDbContext _db;
    private readonly IClock _clock;
    private readonly IInviteTokenFactory _tokens;
    private readonly IEmailSender _email;
    private readonly IPlatformAuditService _audit;
    private readonly ICurrentUser _currentUser;
    private readonly IPasswordHasher<User> _hasher;

    public PlatformSchoolsService(
        PlatformDbContext db,
        IClock clock,
        IInviteTokenFactory tokens,
        IEmailSender email,
        IPlatformAuditService audit,
        ICurrentUser currentUser,
        IPasswordHasher<User> hasher)
    {
        _db = db;
        _clock = clock;
        _tokens = tokens;
        _email = email;
        _audit = audit;
        _currentUser = currentUser;
        _hasher = hasher;
    }

    public async Task<IReadOnlyList<PlatformSchoolDto>> ListAsync(int page, int pageSize, string? search, CancellationToken ct = default)
    {
        var p = Math.Max(1, page);
        var s = Math.Clamp(pageSize, 1, 200);

        var query = _db.Schools.AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var pattern = $"%{search.Trim()}%";
            query = query.Where(x => EF.Functions.ILike(x.Subdomain, pattern)
                                     || EF.Functions.ILike(x.Name, pattern));
        }

        var rows = await query
            .OrderByDescending(x => x.CreatedAt)
            .Skip((p - 1) * s).Take(s)
            .ToListAsync(ct);

        return await ProjectAsync(rows, ct);
    }

    public async Task<PlatformSchoolDto?> GetAsync(Guid id, CancellationToken ct = default)
    {
        var row = await _db.Schools.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (row is null)
        {
            return null;
        }
        var dtos = await ProjectAsync([row], ct);
        return dtos.SingleOrDefault();
    }

    public async Task SuspendAsync(Guid id, SuspendSchoolDto request, CancellationToken ct = default)
    {
        var school = await _db.Schools.FirstOrDefaultAsync(x => x.Id == id, ct)
            ?? throw new NotFoundException("school_not_found", "School not found.");

        if (string.IsNullOrWhiteSpace(request.Reason))
        {
            throw new DomainException("missing_reason", "A reason is required to suspend a school.");
        }

        school.Status = SchoolStatus.Suspended;
        school.UpdatedAt = _clock.UtcNow;
        await _db.SaveChangesAsync(ct);

        var payload = JsonSerializer.Serialize(new { reason = request.Reason });
        await _audit.LogAsync(
            entityType: "School",
            entityId: school.Id.ToString(),
            action: AuditAction.BusinessEvent,
            code: "platform.schools.suspend",
            schoolId: school.Id,
            afterJson: payload,
            ct: ct);
    }

    public async Task ReactivateAsync(Guid id, CancellationToken ct = default)
    {
        var school = await _db.Schools.FirstOrDefaultAsync(x => x.Id == id, ct)
            ?? throw new NotFoundException("school_not_found", "School not found.");

        school.Status = SchoolStatus.Active;
        school.UpdatedAt = _clock.UtcNow;
        await _db.SaveChangesAsync(ct);

        await _audit.LogAsync(
            entityType: "School",
            entityId: school.Id.ToString(),
            action: AuditAction.BusinessEvent,
            code: "platform.schools.reactivate",
            schoolId: school.Id,
            ct: ct);
    }

    public async Task<PlatformStatsDto> GetStatsAsync(CancellationToken ct = default)
    {
        var statuses = await _db.Schools
            .GroupBy(s => s.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .ToListAsync(ct);

        int countOf(SchoolStatus s) => statuses.FirstOrDefault(x => x.Status == s)?.Count ?? 0;

        var totalStudents = await _db.Set<Soma.Modules.Students.Entities.Student>().CountAsync(ct);
        var totalUsers = await _db.Users.CountAsync(ct);

        return new PlatformStatsDto(
            TotalSchools: statuses.Sum(x => x.Count),
            ActiveSchools: countOf(SchoolStatus.Active),
            SuspendedSchools: countOf(SchoolStatus.Suspended),
            PendingVerificationSchools: countOf(SchoolStatus.PendingVerification),
            TotalStudents: totalStudents,
            TotalUsers: totalUsers);
    }

    public async Task<SubdomainAvailabilityDto> CheckSubdomainAsync(string subdomain, CancellationToken ct = default)
    {
        var normalized = SubdomainPolicy.Normalize(subdomain);
        if (!SubdomainPolicy.IsValidFormat(normalized))
        {
            return new SubdomainAvailabilityDto(normalized, false, SubdomainAvailabilityReason.InvalidFormat);
        }
        if (SubdomainPolicy.IsReserved(normalized))
        {
            return new SubdomainAvailabilityDto(normalized, false, SubdomainAvailabilityReason.Reserved);
        }
        var taken = await _db.Schools.AnyAsync(s => s.Subdomain == normalized, ct);
        return taken
            ? new SubdomainAvailabilityDto(normalized, false, SubdomainAvailabilityReason.Taken)
            : new SubdomainAvailabilityDto(normalized, true, SubdomainAvailabilityReason.Available);
    }

    public async Task<CreatePlatformSchoolResponseDto> CreateAsync(CreatePlatformSchoolDto request, CancellationToken ct = default)
    {
        var subdomain = SubdomainPolicy.Normalize(request.Subdomain);

        if (SubdomainPolicy.IsReserved(subdomain))
        {
            throw new ConflictException($"Subdomain '{subdomain}' is reserved.");
        }

        // Operator self-onboarding would be the first step in a
        // privilege-escalation pattern (operator → school owner → impersonate
        // themselves with elevated scope). Block at creation rather than try
        // to detect it later. The platform JWT doesn't issue an `email` claim
        // today, so we look up the operator's email by id from platform_users
        // instead of trusting _currentUser.Email (which is null for platform
        // sessions).
        if (_currentUser.IsAuthenticated && _currentUser.Id != Guid.Empty)
        {
            var operatorEmail = await _db.PlatformUsers
                .Where(u => u.Id == _currentUser.Id)
                .Select(u => u.Email)
                .FirstOrDefaultAsync(ct);
            if (!string.IsNullOrEmpty(operatorEmail)
                && string.Equals(operatorEmail, request.OwnerEmail, StringComparison.OrdinalIgnoreCase))
            {
                throw new DomainException(
                    "operator_self_onboard_forbidden",
                    "An operator cannot assign themselves as the owner of a school they create.");
            }
        }

        if (await _db.Schools.AnyAsync(s => s.Subdomain == subdomain, ct))
        {
            throw new ConflictException($"Subdomain '{subdomain}' is already taken.");
        }

        var tier = await _db.SubscriptionTiers
            .FirstOrDefaultAsync(t => t.Slug == request.TierSlug, ct)
            ?? throw new DomainException("tier_not_found", $"Tier '{request.TierSlug}' does not exist.");

        if (!tier.IsActive)
        {
            throw new DomainException("tier_inactive", $"Tier '{request.TierSlug}' is not active.");
        }

        // Email collision is checked per-school in the spec, but the existing
        // schema treats Users.Email as globally unique within non-deleted
        // rows (see OnboardingService), so we keep parity.
        if (await _db.Users.AnyAsync(u => u.Email == request.OwnerEmail && u.DeletedAt == null, ct))
        {
            throw new ConflictException($"Email '{request.OwnerEmail}' is already registered.");
        }

        var now = _clock.UtcNow;

        var school = new School
        {
            Id = Guid.CreateVersion7(),
            Subdomain = subdomain,
            Name = request.SchoolName,
            PrimaryColor = request.BrandPrimaryColor,
            Status = SchoolStatus.PendingVerification,
            CreatedAt = now,
        };
        _db.Schools.Add(school);

        var token = _tokens.Create();
        var user = new User
        {
            Id = Guid.CreateVersion7(),
            Email = request.OwnerEmail,
            FirstName = request.OwnerFirstName,
            LastName = request.OwnerLastName,
            Status = UserStatus.PendingVerification,
            PasswordHash = "placeholder",
            EmailVerificationTokenHash = token.Hash,
            EmailVerificationExpiresAt = now.Add(InviteLifetime),
            CreatedAt = now,
        };
        // Random placeholder password — the invite-accept flow rewrites this
        // on first sign-in. We must store something hashed because PasswordHash
        // is non-nullable and bcrypt of an empty string is still a valid attack
        // surface if someone discovers it.
        user.PasswordHash = _hasher.HashPassword(user, Guid.NewGuid().ToString("N"));
        _db.Users.Add(user);

        var ownerRoleId = await _db.Roles
            .Where(r => r.SchoolId == null && r.Slug == "school_owner")
            .Select(r => r.Id)
            .FirstAsync(ct);

        _db.SchoolMemberships.Add(new SchoolMembership
        {
            Id = Guid.CreateVersion7(),
            SchoolId = school.Id,
            UserId = user.Id,
            RoleId = ownerRoleId,
            Status = SchoolMembershipStatus.Pending,
            CreatedAt = now,
        });

        _db.SchoolSubscriptions.Add(new SchoolSubscription
        {
            Id = Guid.CreateVersion7(),
            SchoolId = school.Id,
            TierId = tier.Id,
            Status = SubscriptionStatus.Trial,
            StartedAt = now,
            CurrentPeriodEndsAt = now.Add(TrialLifetime),
            CreatedAt = now,
        });

        await _db.SaveChangesAsync(ct);

        var dashboardUrl = $"https://{subdomain}.soma.co.ke";
        var inviteUrl = $"{dashboardUrl}/verify?token={token.Raw}";

        await _email.SendAsync(new EmailMessage(
            ToEmail: request.OwnerEmail,
            ToName: $"{request.OwnerFirstName} {request.OwnerLastName}",
            Subject: $"Your Soma admin has set up {request.SchoolName} for you",
            Body: BuildOperatorInviteBody(request.SchoolName, inviteUrl)),
            ct);

        var auditPayload = JsonSerializer.Serialize(new
        {
            tierSlug = tier.Slug,
            ownerEmail = request.OwnerEmail,
            notes = request.Notes,
        });

        await _audit.LogAsync(
            entityType: "School",
            entityId: school.Id.ToString(),
            action: AuditAction.Created,
            code: "platform.schools.create",
            schoolId: school.Id,
            afterJson: auditPayload,
            ct: ct);

        return new CreatePlatformSchoolResponseDto(
            SchoolId: school.Id,
            Subdomain: subdomain,
            OwnerEmail: request.OwnerEmail,
            DashboardUrl: dashboardUrl,
            InviteUrl: inviteUrl);
    }

    public async Task<ResendInviteResponseDto> ResendInviteAsync(Guid schoolId, CancellationToken ct = default)
    {
        var school = await _db.Schools.FirstOrDefaultAsync(s => s.Id == schoolId, ct)
            ?? throw new NotFoundException("school_not_found", "School not found.");

        if (school.Status == SchoolStatus.Active)
        {
            throw new DomainException(
                "school_already_active",
                "Cannot resend invite — the school is already active.");
        }

        var ownerRoleId = await _db.Roles
            .Where(r => r.SchoolId == null && r.Slug == "school_owner")
            .Select(r => r.Id)
            .FirstAsync(ct);

        var membership = await _db.SchoolMemberships
            .Where(m => m.SchoolId == schoolId && m.RoleId == ownerRoleId)
            .OrderBy(m => m.CreatedAt)
            .FirstOrDefaultAsync(ct)
            ?? throw new NotFoundException("school_owner_missing", "No owner is attached to this school.");

        var owner = await _db.Users.FirstOrDefaultAsync(u => u.Id == membership.UserId, ct)
            ?? throw new NotFoundException("school_owner_missing", "No owner is attached to this school.");

        var now = _clock.UtcNow;
        var token = _tokens.Create();
        owner.EmailVerificationTokenHash = token.Hash;
        owner.EmailVerificationExpiresAt = now.Add(InviteLifetime);
        owner.UpdatedAt = now;
        await _db.SaveChangesAsync(ct);

        var dashboardUrl = $"https://{school.Subdomain}.soma.co.ke";
        var inviteUrl = $"{dashboardUrl}/verify?token={token.Raw}";

        await _email.SendAsync(new EmailMessage(
            ToEmail: owner.Email,
            ToName: $"{owner.FirstName} {owner.LastName}",
            Subject: $"Your Soma invite for {school.Name} has been resent",
            Body: BuildOperatorInviteBody(school.Name, inviteUrl)),
            ct);

        await _audit.LogAsync(
            entityType: "School",
            entityId: school.Id.ToString(),
            action: AuditAction.BusinessEvent,
            code: "platform.schools.resend_invite",
            schoolId: school.Id,
            ct: ct);

        return new ResendInviteResponseDto(
            SchoolId: school.Id,
            Subdomain: school.Subdomain,
            OwnerEmail: owner.Email,
            InviteUrl: inviteUrl);
    }

    private async Task<List<PlatformSchoolDto>> ProjectAsync(IReadOnlyCollection<School> schools, CancellationToken ct)
    {
        var schoolIds = schools.Select(s => s.Id).ToList();
        var subs = await _db.SchoolSubscriptions
            .Where(x => schoolIds.Contains(x.SchoolId))
            .OrderByDescending(x => x.StartedAt)
            .ToListAsync(ct);
        var tiers = await _db.SubscriptionTiers.ToDictionaryAsync(t => t.Id, t => t.Slug, ct);
        var latestSubBySchool = subs
            .GroupBy(x => x.SchoolId)
            .ToDictionary(g => g.Key, g => g.First());

        return schools.Select(s =>
        {
            var slug = latestSubBySchool.TryGetValue(s.Id, out var sub)
                && tiers.TryGetValue(sub.TierId, out var tierSlug)
                ? tierSlug
                : "starter";
            return new PlatformSchoolDto(s.Id, s.Subdomain, s.Name, s.Status, slug, s.CreatedAt);
        }).ToList();
    }

    private static string BuildOperatorInviteBody(string schoolName, string inviteUrl) =>
        $"""
        Hello,

        A Soma admin has set up {schoolName} for you. Click the link below to
        finish creating your account and choose a password:

        {inviteUrl}

        This link expires in 7 days. If it expires, ask your Soma contact to
        resend the invite.
        """;
}
