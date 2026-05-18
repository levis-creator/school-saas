using Soma.Modules.Identity.Entities;

namespace Soma.Modules.Platform.Dtos;

public sealed record PlatformSchoolDto(
    Guid Id,
    string Subdomain,
    string Name,
    SchoolStatus Status,
    string TierSlug,
    DateTimeOffset CreatedAt);
