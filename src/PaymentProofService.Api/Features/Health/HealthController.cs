using Microsoft.AspNetCore.Mvc;

namespace PaymentProofService.Api.Features.Health;

[ApiController]
[Route("health")]
public sealed class HealthController : ControllerBase
{
    [HttpGet]
    public IActionResult Get()
    {
        return Ok(new
        {
            status = "ok",
        });
    }
}