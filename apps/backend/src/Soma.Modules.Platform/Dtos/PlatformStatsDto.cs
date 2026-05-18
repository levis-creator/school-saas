namespace Soma.Modules.Platform.Dtos;

public sealed record PlatformStatsDto(
    int TotalSchools,
    int ActiveSchools,
    int SuspendedSchools,
    int PendingVerificationSchools,
    int TotalStudents,
    int TotalUsers);
