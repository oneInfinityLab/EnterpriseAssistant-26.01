namespace EnterpriseAssistant.Web.Controllers;

using System.Collections.Generic;
using EnterpriseAssistant.Core.Models;
using EnterpriseAssistant.Core.Models.Dashboard;
using EnterpriseAssistant.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

[ApiController]
[Route("api/dashboard")]
[Authorize]
public sealed class DashboardController : ControllerBase
{
    private readonly DashboardService _dashboardService;

    public DashboardController(DashboardService dashboardService)
    {
        _dashboardService = dashboardService;
    }

    [HttpGet("summary")]
    [ProducesResponseType(typeof(DashboardSummaryDto), StatusCodes.Status200OK)]
    public ActionResult<DashboardSummaryDto> GetSummary()
    {
        return Ok(_dashboardService.GetSummary());
    }

    [HttpGet("metrics")]
    [ProducesResponseType(typeof(DashboardMetricsResponse), StatusCodes.Status200OK)]
    public ActionResult<DashboardMetricsResponse> GetMetrics()
    {
        return Ok(_dashboardService.GetMetrics());
    }

    [HttpGet("recent-requests")]
    [ProducesResponseType(typeof(IReadOnlyList<RecentRequestDto>), StatusCodes.Status200OK)]
    public ActionResult<IReadOnlyList<RecentRequestDto>> GetRecentRequests()
    {
        return Ok(_dashboardService.GetRecentRequests());
    }

    [HttpGet("activity-feed")]
    [ProducesResponseType(typeof(IReadOnlyList<ActivityFeedItemDto>), StatusCodes.Status200OK)]
    public ActionResult<IReadOnlyList<ActivityFeedItemDto>> GetActivityFeed()
    {
        return Ok(_dashboardService.GetActivityFeed());
    }

    [HttpGet("plugin-health")]
    [ProducesResponseType(typeof(IReadOnlyList<PluginHealthDto>), StatusCodes.Status200OK)]
    public ActionResult<IReadOnlyList<PluginHealthDto>> GetPluginHealth()
    {
        return Ok(_dashboardService.GetPluginHealth());
    }

    [HttpGet("workflow-analytics")]
    [ProducesResponseType(typeof(WorkflowAnalyticsDto), StatusCodes.Status200OK)]
    public ActionResult<WorkflowAnalyticsDto> GetWorkflowAnalytics()
    {
        return Ok(_dashboardService.GetWorkflowAnalytics());
    }
}
