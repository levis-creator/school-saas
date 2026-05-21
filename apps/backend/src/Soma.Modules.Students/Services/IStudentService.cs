using Soma.Common.Dtos;
using Soma.Modules.Students.Dtos;

namespace Soma.Modules.Students.Services;

public interface IStudentService
{
    Task<PaginatedResponse<StudentListItemDto>> ListAsync(
        PaginationDto pagination,
        string? search,
        Guid? classId,
        CancellationToken ct = default);

    Task<IReadOnlyList<ClassListItemDto>> ListClassesAsync(CancellationToken ct = default);

    Task<StudentResponseDto?> GetAsync(Guid id, CancellationToken ct = default);

    Task<StudentResponseDto> CreateAsync(CreateStudentDto request, CancellationToken ct = default);

    Task<StudentResponseDto> UpdateAsync(Guid id, UpdateStudentDto request, CancellationToken ct = default);

    Task<StudentResponseDto> TransferAsync(Guid id, TransferStudentDto request, CancellationToken ct = default);

    Task DeleteAsync(Guid id, CancellationToken ct = default);

    // Stores (replacing any existing) the student's photo and returns the
    // updated record. contentType must be one of the supported image types.
    Task<StudentResponseDto> SetPhotoAsync(Guid id, Stream content, string contentType, CancellationToken ct = default);

    // Removes the student's photo (no-op if there isn't one) and returns the
    // updated record.
    Task<StudentResponseDto> RemovePhotoAsync(Guid id, CancellationToken ct = default);

    // Opens the student's photo for streaming, or null if there's no photo.
    Task<StudentPhotoFile?> GetPhotoAsync(Guid id, CancellationToken ct = default);

    // Links (userId set) or unlinks (null) the student's own user account. The
    // user must be a member of the school; one user maps to at most one student.
    Task<StudentResponseDto> SetUserAsync(Guid id, Guid? userId, CancellationToken ct = default);
}
