using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Soma.Modules.Identity.Dtos.Public;
using Soma.Modules.Identity.Services;

namespace Soma.Modules.Identity.Controllers;

[ApiController]
[Route("public/pricing")]
[AllowAnonymous]
public sealed class PublicPricingController : ControllerBase
{
    private readonly IPricingService _service;

    public PublicPricingController(IPricingService service)
    {
        _service = service;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<SubscriptionTierDto>>> Get(CancellationToken ct) =>
        Ok(await _service.ListTiersAsync(ct));
}
