using Microsoft.Extensions.DependencyInjection;
using Soma.Infrastructure.Auth.Jwt;

namespace Soma.Api.IntegrationTests.Fixtures;

// Mints school JWTs directly via IJwtIssuer so tests can stage arbitrary claim
// shapes (different role_slug, custom permission/feature sets, mismatched
// school_id, etc.) without going through the login endpoint.
internal static class TestJwt
{
    public static string MintSchoolToken(
        IServiceProvider services,
        Guid userId,
        Guid schoolId,
        string roleSlug = "bursar",
        IReadOnlyList<string>? permissions = null,
        IReadOnlyList<string>? features = null)
    {
        var issuer = services.GetRequiredService<IJwtIssuer>();
        var issued = issuer.IssueSchoolToken(
            userId,
            schoolId,
            roleId: Guid.NewGuid(),
            roleSlug,
            membershipId: Guid.NewGuid(),
            permissions ?? [],
            features ?? [],
            scope: null);
        return issued.Token;
    }
}
