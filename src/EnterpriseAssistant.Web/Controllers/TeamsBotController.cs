namespace EnterpriseAssistant.Web.Controllers;

using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using EnterpriseAssistant.Core.Interfaces;
using EnterpriseAssistant.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

/// <summary>
/// Microsoft Teams Bot Framework activity adapter sharing the core IAssistantOrchestrator
/// and returning Adaptive Card v1.5 responses.
/// </summary>
[ApiController]
[Route("api/teams")]
[Authorize]
[EnableRateLimiting("ApiPolicy")]
public sealed class TeamsBotController : ControllerBase
{
    private readonly IAssistantOrchestrator _orchestrator;
    private readonly AdaptiveCardBuilder _cardBuilder;

    public TeamsBotController(
        IAssistantOrchestrator orchestrator,
        AdaptiveCardBuilder cardBuilder)
    {
        _orchestrator = orchestrator;
        _cardBuilder = cardBuilder;
    }

    [HttpPost("messages")]
    public async Task<IActionResult> HandleMessage(
        [FromBody] TeamsActivityRequest activity,
        CancellationToken cancellationToken)
    {
        if (!string.Equals(activity.Type, "message", System.StringComparison.OrdinalIgnoreCase))
        {
            return Ok(new { type = "trace", text = $"Ignored activity type '{activity.Type}'." });
        }

        var principal = BuildTeamsPrincipal(activity);
        var sessionId = string.IsNullOrWhiteSpace(activity.Conversation?.Id)
            ? "teams-default"
            : $"teams-{activity.Conversation.Id.Trim()}";

        var result = await _orchestrator.ProcessMessageAsync(
            activity.Text,
            sessionId,
            principal,
            cancellationToken);

        var userName = activity.From?.Name ?? User.Identity?.Name ?? "Teams User";
        var card = _cardBuilder.BuildResponseCard(
            "Enterprise Assistant",
            result.Message,
            userName);

        return Ok(new
        {
            type = "message",
            channelId = string.IsNullOrWhiteSpace(activity.ChannelId) ? "msteams" : activity.ChannelId,
            text = result.Message,
            attachments = new[] { card }
        });
    }

    private ClaimsPrincipal BuildTeamsPrincipal(TeamsActivityRequest activity)
    {
        if (string.IsNullOrWhiteSpace(activity.From?.Id))
        {
            return User;
        }

        var claims = new[]
        {
            new Claim("oid", activity.From.Id.Trim()),
            new Claim(ClaimTypes.NameIdentifier, activity.From.Id.Trim()),
            new Claim(ClaimTypes.Name, string.IsNullOrWhiteSpace(activity.From.Name) ? activity.From.Id.Trim() : activity.From.Name.Trim())
        };

        return new ClaimsPrincipal(new ClaimsIdentity(claims, "TeamsBot"));
    }

    public sealed class TeamsActivityRequest
    {
        [Required]
        public string Type { get; init; } = "message";

        [Required]
        [StringLength(4000, MinimumLength = 1)]
        public string Text { get; init; } = string.Empty;

        public string? ChannelId { get; init; } = "msteams";
        public TeamsAccountDto? From { get; init; }
        public TeamsConversationDto? Conversation { get; init; }
    }

    public sealed class TeamsAccountDto
    {
        public string? Id { get; init; }
        public string? Name { get; init; }
    }

    public sealed class TeamsConversationDto
    {
        public string? Id { get; init; }
    }
}
