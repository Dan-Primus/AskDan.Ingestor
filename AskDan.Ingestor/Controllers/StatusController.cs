// Controllers/StatusController.cs
using Microsoft.AspNetCore.Mvc;

[ApiController]
[Route("[controller]")]
public class StatusController : ControllerBase
{
    [HttpGet("healthz")]
    public IActionResult HealthCheck() => Ok("Ask Dan ingestion service is running.");
}

