namespace Soma.Modules.Academics.Dtos;

public sealed record ReportCardJobResponseDto(
    string JobId,
    string StatusUrl);

public sealed record ReportCardLinkDto(
    Guid StudentId,
    string SignedUrl,
    DateTimeOffset ExpiresAt);
