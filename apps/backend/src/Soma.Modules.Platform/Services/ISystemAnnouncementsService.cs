using Soma.Modules.Platform.Dtos;
using Soma.Modules.Platform.Entities;

namespace Soma.Modules.Platform.Services;

public interface ISystemAnnouncementsService
{
    // Admin: every announcement, newest first. Optional audience/severity filter.
    Task<IReadOnlyList<AnnouncementDto>> ListAsync(
        AnnouncementAudience? audience,
        AnnouncementSeverity? severity,
        CancellationToken ct = default);

    Task<AnnouncementDto?> GetAsync(Guid id, CancellationToken ct = default);

    Task<AnnouncementDto> CreateAsync(CreateAnnouncementDto request, Guid actingUserId, CancellationToken ct = default);

    Task<AnnouncementDto> UpdateAsync(Guid id, UpdateAnnouncementDto request, Guid actingUserId, CancellationToken ct = default);

    Task DeleteAsync(Guid id, Guid actingUserId, CancellationToken ct = default);

    // Public: only the announcements currently displayable to the requested
    // audience. The Admins audience is NEVER returned by this method even if
    // requested — admin-targeted messages are not for public consumption.
    Task<IReadOnlyList<PublicAnnouncementDto>> GetActiveForAsync(
        AnnouncementAudience audience,
        CancellationToken ct = default);
}
