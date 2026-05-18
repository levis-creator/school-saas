using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Soma.Common.Abstractions;
using Soma.Common.Email;
using Soma.Common.Exceptions;
using Soma.Common.Subdomains;
using Soma.Infrastructure.Persistence;
using Soma.Modules.Identity.Dtos.Public;
using Soma.Modules.Identity.Entities;
using Soma.Modules.Identity.Services;

namespace Soma.Infrastructure.Auth.Services;

public sealed class OnboardingService : IOnboardingService
{
    private static readonly TimeSpan VerificationLifetime = TimeSpan.FromHours(24);
    private static readonly TimeSpan TrialLifetime = TimeSpan.FromDays(30);

    private readonly PlatformDbContext _platformDb;
    private readonly IPasswordHasher<User> _hasher;
    private readonly IClock _clock;
    private readonly IEmailSender _email;
    private readonly IInviteTokenFactory _tokens;

    public OnboardingService(
        PlatformDbContext platformDb,
        IPasswordHasher<User> hasher,
        IClock clock,
        IEmailSender email,
        IInviteTokenFactory tokens)
    {
        _platformDb = platformDb;
        _hasher = hasher;
        _clock = clock;
        _email = email;
        _tokens = tokens;
    }

    public async Task<SubdomainAvailabilityDto> CheckSubdomainAsync(string subdomain, CancellationToken ct = default)
    {
        var normalized = SubdomainPolicy.Normalize(subdomain);
        if (!SubdomainPolicy.IsValidFormat(normalized))
        {
            return new SubdomainAvailabilityDto(normalized, Available: false, SubdomainAvailabilityReason.InvalidFormat);
        }
        if (SubdomainPolicy.IsReserved(normalized))
        {
            return new SubdomainAvailabilityDto(normalized, Available: false, SubdomainAvailabilityReason.Reserved);
        }
        var taken = await _platformDb.Schools.AnyAsync(s => s.Subdomain == normalized, ct);
        return taken
            ? new SubdomainAvailabilityDto(normalized, Available: false, SubdomainAvailabilityReason.Taken)
            : new SubdomainAvailabilityDto(normalized, Available: true, SubdomainAvailabilityReason.Available);
    }

    public async Task<RegisterSchoolResponseDto> RegisterAsync(RegisterSchoolDto request, CancellationToken ct = default)
    {
        var subdomain = SubdomainPolicy.Normalize(request.Subdomain);
        if (SubdomainPolicy.IsReserved(subdomain))
        {
            throw new ConflictException($"Subdomain '{subdomain}' is reserved.");
        }

        if (await _platformDb.Schools.AnyAsync(s => s.Subdomain == subdomain, ct))
        {
            throw new ConflictException($"Subdomain '{subdomain}' is already taken.");
        }

        if (await _platformDb.Users.AnyAsync(u => u.Email == request.OwnerEmail && u.DeletedAt == null, ct))
        {
            throw new ConflictException($"Email '{request.OwnerEmail}' is already registered.");
        }

        var now = _clock.UtcNow;

        // PlatformDbContext bypasses RLS and tenant filters, so we can stage
        // cross-tenant rows in one transaction. The school comes up in
        // PendingVerification status; verification activates everything.
        var school = new School
        {
            Id = Guid.CreateVersion7(),
            Subdomain = subdomain,
            Name = request.SchoolName,
            Status = SchoolStatus.PendingVerification,
            CreatedAt = now,
        };
        _platformDb.Schools.Add(school);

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
            EmailVerificationExpiresAt = now.Add(VerificationLifetime),
            CreatedAt = now,
        };
        user.PasswordHash = _hasher.HashPassword(user, request.OwnerPassword);
        _platformDb.Users.Add(user);

        var ownerRoleId = await _platformDb.Roles
            .Where(r => r.SchoolId == null && r.Slug == "school_owner")
            .Select(r => r.Id)
            .FirstAsync(ct);

        _platformDb.SchoolMemberships.Add(new SchoolMembership
        {
            Id = Guid.CreateVersion7(),
            SchoolId = school.Id,
            UserId = user.Id,
            RoleId = ownerRoleId,
            Status = SchoolMembershipStatus.Pending,
            CreatedAt = now,
        });

        var starterTierId = await _platformDb.SubscriptionTiers
            .Where(t => t.Slug == "starter")
            .Select(t => t.Id)
            .FirstAsync(ct);

        _platformDb.SchoolSubscriptions.Add(new SchoolSubscription
        {
            Id = Guid.CreateVersion7(),
            SchoolId = school.Id,
            TierId = starterTierId,
            Status = SubscriptionStatus.Trial,
            StartedAt = now,
            CurrentPeriodEndsAt = now.Add(TrialLifetime),
            CreatedAt = now,
        });

        await _platformDb.SaveChangesAsync(ct);

        var verifyUrl = $"https://{subdomain}.soma.co.ke/verify?token={token.Raw}";
        await _email.SendAsync(new EmailMessage(
            ToEmail: request.OwnerEmail,
            ToName: $"{request.OwnerFirstName} {request.OwnerLastName}",
            Subject: $"Verify your Soma account for {request.SchoolName}",
            Body: $"Click to verify your account and finish setting up {request.SchoolName}: {verifyUrl}"),
            ct);

        return new RegisterSchoolResponseDto(
            SchoolId: school.Id,
            Subdomain: subdomain,
            OwnerEmail: request.OwnerEmail,
            DashboardUrl: $"https://{subdomain}.soma.co.ke",
            VerifyUrl: verifyUrl);
    }

    public async Task VerifyAsync(VerifySchoolDto request, CancellationToken ct = default)
    {
        var hash = _tokens.Hash(request.Token);
        var now = _clock.UtcNow;

        var user = await _platformDb.Users
            .FirstOrDefaultAsync(u =>
                u.EmailVerificationTokenHash == hash
                && u.DeletedAt == null,
                ct)
            ?? throw new DomainException("invalid_verification_token", "Verification token is invalid.");

        if (user.EmailVerificationExpiresAt is null || user.EmailVerificationExpiresAt <= now)
        {
            throw new DomainException("verification_token_expired", "Verification token has expired.");
        }

        user.Status = UserStatus.Active;
        user.EmailVerifiedAt = now;
        user.EmailVerificationTokenHash = null;
        user.EmailVerificationExpiresAt = null;

        // Activate the school and the owner membership that registration staged.
        // PlatformDbContext sees all rows regardless of tenant filter / RLS.
        var memberships = await _platformDb.SchoolMemberships
            .Where(m => m.UserId == user.Id && m.Status == SchoolMembershipStatus.Pending)
            .ToListAsync(ct);

        foreach (var membership in memberships)
        {
            membership.Status = SchoolMembershipStatus.Active;
            var school = await _platformDb.Schools.FirstAsync(s => s.Id == membership.SchoolId, ct);
            if (school.Status == SchoolStatus.PendingVerification)
            {
                school.Status = SchoolStatus.Active;
            }
        }

        await _platformDb.SaveChangesAsync(ct);
    }
}
