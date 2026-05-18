namespace Soma.Modules.Identity.Dtos.Public;

public sealed record RegisterSchoolResponseDto(
    Guid SchoolId,
    string Subdomain,
    string OwnerEmail,
    string DashboardUrl,
    string VerifyUrl);
