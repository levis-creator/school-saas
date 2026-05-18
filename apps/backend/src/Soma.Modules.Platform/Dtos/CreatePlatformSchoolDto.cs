namespace Soma.Modules.Platform.Dtos;

public sealed record CreatePlatformSchoolDto(
    string Subdomain,
    string SchoolName,
    string TierSlug,
    string OwnerEmail,
    string OwnerFirstName,
    string OwnerLastName,
    string? BrandPrimaryColor = null,
    string? Notes = null);

public sealed record CreatePlatformSchoolResponseDto(
    Guid SchoolId,
    string Subdomain,
    string OwnerEmail,
    string DashboardUrl,
    string InviteUrl);

public sealed record CheckSubdomainDto(string Subdomain);

public sealed record ResendInviteResponseDto(
    Guid SchoolId,
    string Subdomain,
    string OwnerEmail,
    string InviteUrl);
