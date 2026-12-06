namespace EnterpriseAssistant.Web.Controllers;

using System.ComponentModel.DataAnnotations;
using System.Threading;
using System.Threading.Tasks;
using EnterpriseAssistant.Core.Interfaces;
using EnterpriseAssistant.Infrastructure.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

[ApiController]
[Route("api/chat")]
[Authorize]
[EnableRateLimiting("ApiPolicy")]
public sealed class ChatController : ControllerBase
{
    private readonly IAssistantOrchestrator _assistantOrchestrator;
    private readonly IUserContextService _userContextService;

    public ChatController(
        IAssistantOrchestrator assistantOrchestrator,
        IUserContextService userContextService)
    {
        _assistantOrchestrator = assistantOrchestrator;
        _userContextService = userContextService;
    }

    [HttpPost]
    public async Task<IActionResult> Post(
        [FromBody] ChatRequestDto request,
        CancellationToken cancellationToken)
    {
        var sessionId = string.IsNullOrWhiteSpace(request.SessionId)
            ? "default"
            : request.SessionId.Trim();

        var result = await _assistantOrchestrator.ProcessMessageAsync(
            request.Message,
            sessionId,
            User,
            cancellationToken);

        return Ok(new
        {
            success = result.Success,
            response = result.Message,
            sessionId
        });
    }

    [HttpDelete("session/{sessionId?}")]
    public async Task<IActionResult> ClearSession(
        string? sessionId,
        CancellationToken cancellationToken)
    {
        var userContext = _userContextService.GetUserContext(User);
        var key = string.IsNullOrWhiteSpace(sessionId) ? "default" : sessionId.Trim();
        var scopedSessionId = $"{userContext.UserId}:{key}";

        await _assistantOrchestrator.ClearSessionAsync(scopedSessionId, cancellationToken);
        return NoContent();
    }

    public sealed class ChatRequestDto
    {
        [Required(ErrorMessage = "Message is required.")]
        [StringLength(4000, MinimumLength = 1, ErrorMessage = "Message must be between 1 and 4000 characters.")]
        public string Message { get; init; } = string.Empty;

        [StringLength(100)]
        public string? SessionId { get; init; }
    }
}
