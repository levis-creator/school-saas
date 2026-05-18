namespace Soma.Modules.Platform.Dtos;

public sealed record StartImpersonationDto(
    Guid SchoolId,
    Guid UserId,
    string Reason);

public sealed record ImpersonationTokenDto(
    string AccessToken,
    DateTimeOffset ExpiresAt,
    Guid SchoolId,
    Guid UserId,
    Guid PlatformUserId);
