using Soma.Modules.Identity.Entities;

namespace Soma.Modules.Identity.Dtos.Schools;

public sealed record SchoolResponseDto(
    Guid Id,
    string Subdomain,
    string Name,
    string? PrimaryColor,
    string? LogoUrl,
    SchoolStatus Status)
{
    public static SchoolResponseDto From(School s) => new(
        s.Id, s.Subdomain, s.Name, s.PrimaryColor, s.LogoUrl, s.Status);
}
