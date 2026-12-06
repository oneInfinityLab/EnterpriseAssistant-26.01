namespace EnterpriseAssistant.Web.Controllers;

using EnterpriseAssistant.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

[ApiController]
[Route("api/[controller]")]
[AllowAnonymous]
public sealed class HealthController : ControllerBase
{
    /// <summary>
    /// Returns service health status.
    /// </summary>
    [HttpGet]
    public IActionResult Get() => Ok(new HealthResponse { Status = "healthy" });
}
