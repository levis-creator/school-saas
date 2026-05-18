using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Soma.Common.Auth;
using Soma.Common.Features;
using Soma.Modules.Communications.Dtos;
using Soma.Modules.Communications.Permissions;
using Soma.Modules.Communications.Services;

namespace Soma.Modules.Communications.Controllers;

[ApiController]
[Route("sms")]
[Authorize(AuthenticationSchemes = SomaAuthSchemes.School, Policy = "SubdomainMatch")]
[Authorize(Policy = "Feature:" + SomaFeatures.Communications)]
public sealed class SmsController : ControllerBase
{
    private readonly ICommunicationsService _service;

    public SmsController(ICommunicationsService service)
    {
        _service = service;
    }

    [HttpPost("send")]
    [Authorize(Policy = "Permission:" + CommunicationsPermissions.SendSms)]
    [Authorize(Policy = "Feature:" + SomaFeatures.BulkSms)]
    public async Task<ActionResult<IReadOnlyList<SmsMessageDto>>> SendBulk(
        [FromBody] SendSmsDto request,
        CancellationToken ct) =>
        Ok(await _service.SendBulkSmsAsync(request, ct));

    [HttpGet]
    [Authorize(Policy = "Permission:" + CommunicationsPermissions.Read)]
    public async Task<ActionResult<IReadOnlyList<SmsMessageDto>>> List(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 25,
        CancellationToken ct = default) =>
        Ok(await _service.ListSmsAsync(page, pageSize, ct));
}
