namespace Soma.Common.Auth;

public static class SomaJwtClaims
{
    public const string Sub = "sub";
    public const string SchoolId = "school_id";
    public const string RoleId = "role_id";
    public const string RoleSlug = "role_slug";
    public const string MembershipId = "membership_id";
    public const string Permission = "permission";
    public const string Feature = "feature";
    public const string Scope = "scope";
    public const string PlatformUser = "platform_user";
    // Present only on impersonation tokens — carries the platform user ID that
    // initiated the session. The school dashboard renders a banner when this
    // claim is set, and every audited mutation records it as the real actor.
    public const string ImpersonatedBy = "impersonated_by";
}
