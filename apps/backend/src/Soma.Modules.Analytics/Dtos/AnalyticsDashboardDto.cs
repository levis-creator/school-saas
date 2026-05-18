namespace Soma.Modules.Analytics.Dtos;

// Pro-tier dashboard snapshot. All counts/sums are scoped to the current school
// via SomaDbContext's tenant query filter — no school_id appears in the DTO
// because the caller already knows which school they're hitting.
public sealed record AnalyticsDashboardDto(
    EnrollmentStatsDto Enrollment,
    FeesStatsDto Fees,
    AttendanceStatsDto Attendance);

public sealed record EnrollmentStatsDto(
    int TotalActive,
    int TotalInactive,
    int TotalGraduated,
    int TotalTransferred);

public sealed record FeesStatsDto(
    decimal TotalBilledKes,
    decimal TotalCollectedKes,
    decimal TotalOutstandingKes,
    int OutstandingAssignments,
    int PaymentsLast30Days,
    decimal CollectedLast30DaysKes);

public sealed record AttendanceStatsDto(
    DateOnly From,
    DateOnly To,
    int Present,
    int Absent,
    int Late,
    int Excused,
    double PresentRate);
