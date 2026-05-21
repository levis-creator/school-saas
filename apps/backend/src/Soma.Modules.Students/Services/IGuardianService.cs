using Soma.Modules.Students.Dtos;

namespace Soma.Modules.Students.Services;

// Guardians are managed in the context of a student (the join carries the
// per-student primary-contact flag). A guardian may be linked to several
// students (siblings); unlinking the last student soft-deletes the guardian.
public interface IGuardianService
{
    Task<IReadOnlyList<GuardianResponseDto>> ListForStudentAsync(Guid studentId, CancellationToken ct = default);

    Task<GuardianResponseDto> CreateForStudentAsync(Guid studentId, CreateGuardianDto request, CancellationToken ct = default);

    Task<GuardianResponseDto> UpdateAsync(Guid studentId, Guid guardianId, UpdateGuardianDto request, CancellationToken ct = default);

    // Links an existing guardian to the student. Idempotent on the link itself
    // (re-linking just updates the primary flag).
    Task<GuardianResponseDto> LinkExistingAsync(Guid studentId, LinkGuardianDto request, CancellationToken ct = default);

    // Removes the student↔guardian link; soft-deletes the guardian if no other
    // student still references it.
    Task UnlinkAsync(Guid studentId, Guid guardianId, CancellationToken ct = default);

    // Searches guardians in the tenant for the link picker.
    Task<IReadOnlyList<GuardianSearchItemDto>> SearchAsync(string? search, CancellationToken ct = default);

    // Links (userId set) or unlinks (null) the guardian's user account. The
    // user must be a member of the school; one user maps to at most one guardian.
    Task<GuardianResponseDto> SetUserAsync(Guid studentId, Guid guardianId, Guid? userId, CancellationToken ct = default);
}
