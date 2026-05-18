namespace Soma.Infrastructure.Auth.Jwt;

public interface IJwtIssuer
{
    JwtIssued IssueSchoolToken(
        Guid userId,
        Guid schoolId,
        Guid roleId,
        string roleSlug,
        Guid membershipId,
        IReadOnlyList<string> permissions,
        IReadOnlyList<string> features,
        string? scope);

    JwtIssued IssuePlatformToken(
        Guid userId,
        Guid roleId,
        string roleSlug,
        IReadOnlyList<string> permissions);

    // Mints a school-scheme token that impersonates a school user; carries an
    // impersonated_by claim with the originating platform user ID. Per §6 these
    // tokens are non-refreshable and live for only 15 minutes.
    JwtIssued IssueImpersonationToken(
        Guid impersonatedUserId,
        Guid schoolId,
        Guid roleId,
        string roleSlug,
        Guid membershipId,
        IReadOnlyList<string> permissions,
        IReadOnlyList<string> features,
        Guid platformUserId);
}
