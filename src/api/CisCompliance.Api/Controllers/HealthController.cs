using Microsoft.AspNetCore.Mvc;

namespace CisCompliance.Api.Controllers;

// Callers can use HTTPs GET /api/health → {"status":"ok"}.
//  to check web server liveness only; doesn't check DB,
//  rules or OpenAI.

[ApiController]
[Route("api/[controller]")]
public class HealthController : ControllerBase
{
    [HttpGet]
    public IActionResult Get() => Ok(new { status = "ok" });
}
