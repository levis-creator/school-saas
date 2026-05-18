using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Soma.Modules.Platform.Dtos;
using Soma.Modules.Platform.Entities;
using Soma.Modules.Platform.Services;

namespace Soma.Modules.Platform.Controllers;

[ApiController]
[Route("public/announcements")]
[AllowAnonymous]
public sealed class PublicAnnouncementsController : ControllerBase
{
    private readonly ISystemAnnouncementsService _service;

    public PublicAnnouncementsController(ISystemAnnouncementsService service)
    {
        _service = service;
    }

    // Read-only feed of currently-active announcements for the requested
    // audience. Admin-audience announcements are filtered out by the service
    // regardless of the query parameter — they're never public.
    //
    // Default audience is `Schools` because the most common caller is the
    // school dashboard (apps/frontend); marketing site callers should pass
    // audience=All explicitly.
    [HttpGet]
    public Task<IReadOnlyList<PublicAnnouncementDto>> Get(
        [FromQuery] AnnouncementAudience audience = AnnouncementAudience.Schools,
        CancellationToken ct = default) =>
        _service.GetActiveForAsync(audience, ct);
}
