using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Soma.Common.Auth;
using Soma.Common.Permissions;
using Soma.Modules.Identity.Dtos.Schools;
using Soma.Modules.Identity.Services;

namespace Soma.Modules.Identity.Controllers;

[ApiController]
[Route("schools/me")]
[Authorize(AuthenticationSchemes = SomaAuthSchemes.School, Policy = "SubdomainMatch")]
public sealed class SchoolsController : ControllerBase
{
    private readonly ISchoolService _service;

    public SchoolsController(ISchoolService service)
    {
        _service = service;
    }

    [HttpGet]
    public async Task<ActionResult<SchoolResponseDto>> GetCurrent(CancellationToken ct) =>
        Ok(await _service.GetCurrentAsync(ct));

    [HttpPost("logo")]
    [Authorize(Policy = "Permission:" + SomaPermissions.SettingsWrite)]
    [RequestSizeLimit(4 * 1024 * 1024)]
    public async Task<ActionResult<SchoolResponseDto>> UploadLogo(
        IFormFile file,
        CancellationToken ct)
    {
        if (file is null || file.Length == 0)
        {
            return BadRequest(new { error = "missing_file" });
        }

        await using var stream = file.OpenReadStream();
        var result = await _service.UpdateLogoAsync(
            new LogoUpload(stream, file.ContentType, file.FileName),
            ct);
        return Ok(result);
    }
}
