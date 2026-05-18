using Soma.Modules.Attendance.Dtos;

namespace Soma.Modules.Attendance.Services;

public interface IAttendanceService
{
    Task<IReadOnlyList<AttendanceRecordDto>> MarkAsync(MarkAttendanceDto request, CancellationToken ct = default);

    Task<IReadOnlyList<AttendanceRecordDto>> ListForClassDayAsync(Guid classId, DateOnly date, CancellationToken ct = default);

    Task<IReadOnlyList<AttendanceRecordDto>> ListForStudentRangeAsync(Guid studentId, DateOnly from, DateOnly to, CancellationToken ct = default);
}
