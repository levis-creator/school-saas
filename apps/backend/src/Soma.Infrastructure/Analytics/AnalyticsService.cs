using Microsoft.EntityFrameworkCore;
using Soma.Common.Abstractions;
using Soma.Infrastructure.Persistence;
using Soma.Modules.Analytics.Dtos;
using Soma.Modules.Analytics.Services;
using Soma.Modules.Attendance.Entities;
using Soma.Modules.Fees.Entities;
using Soma.Modules.Students.Entities;

namespace Soma.Infrastructure.Analytics;

// Tenant-scoped aggregates. Every DbSet read here goes through SomaDbContext's
// global query filter, so cross-tenant leakage is impossible by construction.
// Counts/sums use server-side GROUP BY rather than .ToList() + LINQ to stay
// O(rows-returned-by-aggregate), not O(rows-in-table).
public sealed class AnalyticsService : IAnalyticsService
{
    private static readonly TimeSpan AttendanceWindow = TimeSpan.FromDays(30);
    private static readonly TimeSpan RecentPaymentsWindow = TimeSpan.FromDays(30);

    private readonly SomaDbContext _db;
    private readonly IClock _clock;

    public AnalyticsService(SomaDbContext db, IClock clock)
    {
        _db = db;
        _clock = clock;
    }

    public async Task<AnalyticsDashboardDto> GetDashboardAsync(CancellationToken ct = default)
    {
        var enrollment = await GetEnrollmentAsync(ct);
        var fees = await GetFeesAsync(ct);
        var attendance = await GetAttendanceAsync(ct);
        return new AnalyticsDashboardDto(enrollment, fees, attendance);
    }

    private async Task<EnrollmentStatsDto> GetEnrollmentAsync(CancellationToken ct)
    {
        var counts = await _db.Students
            .GroupBy(s => s.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .ToListAsync(ct);

        int countOf(StudentStatus status) =>
            counts.FirstOrDefault(c => c.Status == status)?.Count ?? 0;

        return new EnrollmentStatsDto(
            TotalActive: countOf(StudentStatus.Active),
            TotalInactive: countOf(StudentStatus.Suspended) + countOf(StudentStatus.Withdrawn),
            TotalGraduated: countOf(StudentStatus.Graduated),
            TotalTransferred: countOf(StudentStatus.Transferred));
    }

    private async Task<FeesStatsDto> GetFeesAsync(CancellationToken ct)
    {
        // Single round-trip for billed/collected/outstanding rollup.
        var totals = await _db.FeeAssignments
            .GroupBy(_ => 1)
            .Select(g => new
            {
                Billed = g.Sum(a => a.TotalKes),
                Collected = g.Sum(a => a.PaidKes),
                OutstandingCount = g.Count(a => a.Status != FeeAssignmentStatus.Paid
                                              && a.Status != FeeAssignmentStatus.Cancelled),
            })
            .FirstOrDefaultAsync(ct);

        var billed = totals?.Billed ?? 0m;
        var collected = totals?.Collected ?? 0m;
        var outstandingCount = totals?.OutstandingCount ?? 0;

        var cutoff = _clock.UtcNow.Subtract(RecentPaymentsWindow);
        var recent = await _db.Payments
            .Where(p => p.PaidAt >= cutoff)
            .GroupBy(_ => 1)
            .Select(g => new { Count = g.Count(), Sum = g.Sum(p => p.AmountKes) })
            .FirstOrDefaultAsync(ct);

        return new FeesStatsDto(
            TotalBilledKes: billed,
            TotalCollectedKes: collected,
            TotalOutstandingKes: billed - collected,
            OutstandingAssignments: outstandingCount,
            PaymentsLast30Days: recent?.Count ?? 0,
            CollectedLast30DaysKes: recent?.Sum ?? 0m);
    }

    private async Task<AttendanceStatsDto> GetAttendanceAsync(CancellationToken ct)
    {
        var to = DateOnly.FromDateTime(_clock.UtcNow.UtcDateTime);
        var from = to.AddDays(-(int)AttendanceWindow.TotalDays);

        var rows = await _db.AttendanceRecords
            .Where(r => r.Date >= from && r.Date <= to)
            .GroupBy(r => r.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .ToListAsync(ct);

        int countOf(AttendanceStatus status) =>
            rows.FirstOrDefault(r => r.Status == status)?.Count ?? 0;

        var present = countOf(AttendanceStatus.Present);
        var absent = countOf(AttendanceStatus.Absent);
        var late = countOf(AttendanceStatus.Late);
        var excused = countOf(AttendanceStatus.Excused);
        var total = present + absent + late + excused;
        var presentRate = total == 0 ? 0d : Math.Round((double)present / total, 4);

        return new AttendanceStatsDto(from, to, present, absent, late, excused, presentRate);
    }
}
