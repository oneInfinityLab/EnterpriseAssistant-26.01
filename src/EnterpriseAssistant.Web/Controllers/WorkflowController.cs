namespace EnterpriseAssistant.Web.Controllers;

using EnterpriseAssistant.Core.Interfaces;
using EnterpriseAssistant.Core.Models;
using EnterpriseAssistant.Plugins;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

/// <summary>
/// Handles enterprise workflow operations (Issue Management, POC Requests, Weekend Exclusions).
/// </summary>
[ApiController]
[Route("api/workflow")]
[Authorize]
[EnableRateLimiting("ApiPolicy")]
public sealed class WorkflowController : ControllerBase
{
    private readonly IssuePlugin _issuePlugin;
    private readonly PocPlugin _pocPlugin;
    private readonly WeekendExclusionPlugin _weekendPlugin;
    private readonly AzureVmPlugin _azureVmPlugin;
    private readonly IActivityFeedService _activityFeedService;

    public WorkflowController(
        IssuePlugin issuePlugin,
        PocPlugin pocPlugin,
        WeekendExclusionPlugin weekendPlugin,
        AzureVmPlugin azureVmPlugin,
        IActivityFeedService activityFeedService)
    {
        _issuePlugin = issuePlugin;
        _pocPlugin = pocPlugin;
        _weekendPlugin = weekendPlugin;
        _azureVmPlugin = azureVmPlugin;
        _activityFeedService = activityFeedService;
    }

    [HttpPost("issue")]
    [ProducesResponseType(typeof(IssueResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public IActionResult CreateIssue([FromBody] IssueRequest request)
    {
        var response = _issuePlugin.CreateIssue(request, User);
        _activityFeedService.AddActivity($"Issue Created - {response.Title}");
        return Created($"/api/workflow/issue/{response.Id}", response);
    }

    [HttpPost("poc")]
    [ProducesResponseType(typeof(PocResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public IActionResult CreatePoc([FromBody] PocRequest request)
    {
        var response = _pocPlugin.CreatePoc(request, User);
        _activityFeedService.AddActivity($"POC Submitted - {response.Title}");
        return Created($"/api/workflow/poc/{response.Id}", response);
    }

    [HttpPost("weekend")]
    [ProducesResponseType(typeof(WeekendExclusionResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public IActionResult CreateWeekendExclusion([FromBody] WeekendExclusionRequest request)
    {
        var response = _weekendPlugin.CreateWeekendExclusion(request, User);
        _activityFeedService.AddActivity($"Weekend Exclusion Submitted - {response.ApplicationName}");
        return Created($"/api/workflow/weekend/{response.Id}", response);
    }

    [HttpPost("azure-vm")]
    [ProducesResponseType(typeof(AzureVmActionResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ExecuteAzureVmAction(
        [FromBody] AzureVmActionRequest request,
        CancellationToken cancellationToken)
    {
        var response = await _azureVmPlugin.ExecuteActionAsync(request, User, cancellationToken);
        _activityFeedService.AddActivity($"Azure VM {response.Action} - {response.VmName}");
        return Created($"/api/workflow/azure-vm/{response.Id}", response);
    }

    [HttpPost("azure-vm/{id}/approve")]
    [ProducesResponseType(typeof(AzureVmActionResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ApproveAzureVmAction(
        string id,
        CancellationToken cancellationToken)
    {
        var response = await _azureVmPlugin.ApproveActionAsync(id, User, cancellationToken);
        if (response is null)
        {
            return NotFound(new { error = "Azure VM action not found for current user." });
        }

        _activityFeedService.AddActivity($"Azure VM Approved ({response.Action}) - {response.VmName}");
        return Ok(response);
    }
}
