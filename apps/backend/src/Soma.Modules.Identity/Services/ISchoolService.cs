using Soma.Modules.Identity.Dtos.Schools;

namespace Soma.Modules.Identity.Services;

public interface ISchoolService
{
    Task<SchoolResponseDto> GetCurrentAsync(CancellationToken ct = default);

    Task<SchoolResponseDto> UpdateLogoAsync(LogoUpload upload, CancellationToken ct = default);
}

public sealed record LogoUpload(Stream Content, string ContentType, string FileName);
