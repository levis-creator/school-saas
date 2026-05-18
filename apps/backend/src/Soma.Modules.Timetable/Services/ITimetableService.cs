using Soma.Modules.Timetable.Dtos;

namespace Soma.Modules.Timetable.Services;

public interface ITimetableService
{
    Task<TimetableSlotDto> CreateAsync(UpsertTimetableSlotDto request, CancellationToken ct = default);

    Task<IReadOnlyList<TimetableSlotDto>> ListForClassAsync(Guid classId, CancellationToken ct = default);

    Task<IReadOnlyList<TimetableSlotDto>> ListForTeacherAsync(Guid teacherUserId, CancellationToken ct = default);

    Task DeleteAsync(Guid id, CancellationToken ct = default);
}
