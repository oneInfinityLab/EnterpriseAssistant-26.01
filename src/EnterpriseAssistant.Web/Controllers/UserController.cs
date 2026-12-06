namespace EnterpriseAssistant.Web.Controllers;

using EnterpriseAssistant.Infrastructure.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public sealed class UserController : ControllerBase
{
    private readonly IUserContextService _userContextService;
    private readonly IWebHostEnvironment _environment;

    public UserController(
        IUserContextService userContextService,
        IWebHostEnvironment environment)
    {
        _userContextService = userContextService;
        _environment = environment;
    }

    [HttpGet]
    public IActionResult Get()
    {
        var userContext = _userContextService.GetUserContext(User);

        return Ok(new
        {
            userId = userContext.UserId,
            userName = userContext.UserName,
            email = userContext.Email,
            environment = _environment.EnvironmentName,
            authScheme = User.Identity?.AuthenticationType ?? "Unknown"
        });
    }
}
