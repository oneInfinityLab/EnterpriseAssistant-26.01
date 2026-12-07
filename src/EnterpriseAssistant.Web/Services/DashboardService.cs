namespace EnterpriseAssistant.Web.Services;

using System;
using System.Collections.Generic;
using System.Linq;
using EnterpriseAssistant.Core.Interfaces;
using EnterpriseAssistant.Core.Models;
using EnterpriseAssistant.Core.Models.Dashboard;
using EnterpriseAssistant.Infrastructure.AI;

/// <summary>
/// Aggregates operational metrics, chronological request history,
/// live plugin health, and analytics for the dashboard.
/// </summary>
public sealed class DashboardService
{
    private readonly IIssueRepository _issueRepository;
    private readonly IPocRepository _pocRepository;
    private readonly IWeekendExclusionRepository _weekendRepository;
    private readonly IAzureVmRepository _azureVmRepository;
    private readonly IAribaRepository _aribaRepository;
    private readonly IActivityFeedService _activityFeedService;
    private readonly PluginRegistry _pluginRegistry;
    private readonly AzureOpenAIService _azureOpenAIService;
    private readonly IAzureVmExecutor _azureVmExecutor;

    public DashboardService(
        IIssueRepository issueRepository,
        IPocRepository pocRepository,
        IWeekendExclusionRepository weekendRepository,
        IAzureVmRepository azureVmRepository,
        IAribaRepository aribaRepository,
        IActivityFeedService activityFeedService,
        PluginRegistry pluginRegistry,
        AzureOpenAIService azureOpenAIService,
        IAzureVmExecutor azureVmExecutor)
    {
        _issueRepository = issueRepository;
        _pocRepository = pocRepository;
        _weekendRepository = weekendRepository;
        _azureVmRepository = azureVmRepository;
        _aribaRepository = aribaRepository;
        _activityFeedService = activityFeedService;
        _pluginRegistry = pluginRegistry;
        _azureOpenAIService = azureOpenAIService;
        _azureVmExecutor = azureVmExecutor;
    }

    public DashboardSummaryDto GetSummary()
    {
        return new DashboardSummaryDto
        {
            Metrics = GetMetrics(),
            Analytics = GetWorkflowAnalytics(),
            RecentRequests = GetRecentRequests(),
            PluginHealth = GetPluginHealth(),
            ActivityFeed = GetActivityFeed()
        };
    }

    public DashboardMetricsResponse GetMetrics()
    {
        return new DashboardMetricsResponse
        {
            IssueCount = _issueRepository.GetIssueCount(),
            PocCount = _pocRepository.GetPocCount(),
            WeekendExclusionCount = _weekendRepository.GetWeekendExclusionCount(),
            AzureVmActionCount = _azureVmRepository.GetActionCount(),
            AribaRequisitionCount = _aribaRepository.GetRequisitionCount()
        };
    }

    public IReadOnlyList<RecentRequestDto> GetRecentRequests()
    {
        var items = new List<(DateTime Timestamp, RecentRequestDto Dto)>();

        foreach (var issue in _issueRepository.GetAll())
        {
            items.Add((issue.CreatedDate, new RecentRequestDto
            {
                Type = "Issue",
                Id = issue.Id,
                Title = issue.Title
            }));
        }

        foreach (var poc in _pocRepository.GetAll())
        {
            items.Add((poc.RequestedDate, new RecentRequestDto
            {
                Type = "POC",
                Id = poc.Id,
                Title = poc.Title
            }));
        }

        foreach (var weekend in _weekendRepository.GetAll())
        {
            items.Add((weekend.RequestedDate, new RecentRequestDto
            {
                Type = "Weekend",
                Id = weekend.Id,
                Title = weekend.ApplicationName
            }));
        }

        foreach (var vm in _azureVmRepository.GetAll())
        {
            items.Add((vm.RequestedDate, new RecentRequestDto
            {
                Type = "Azure VM",
                Id = vm.Id,
                Title = $"{vm.Action}: {vm.VmName}"
            }));
        }

        foreach (var ariba in _aribaRepository.GetAll())
        {
            items.Add((ariba.RequestedDate, new RecentRequestDto
            {
                Type = "Ariba",
                Id = ariba.Id,
                Title = $"{ariba.ItemDescription} (${ariba.EstimatedCost:N0})"
            }));
        }

        return items
            .OrderByDescending(x => x.Timestamp)
            .Take(10)
            .Select(x => x.Dto)
            .ToList();
    }

    public IReadOnlyList<ActivityFeedItemDto> GetActivityFeed()
    {
        return _activityFeedService.GetActivities();
    }

    public IReadOnlyList<PluginHealthDto> GetPluginHealth()
    {
        var health = _pluginRegistry.GetPlugins()
            .Select(plugin => new PluginHealthDto
            {
                PluginName = plugin.Name,
                Status = "Healthy"
            })
            .ToList();

        health.Add(new PluginHealthDto
        {
            PluginName = "Azure OpenAI",
            Status = _azureOpenAIService.IsEnabled() ? "Healthy" : "Demo Mode"
        });

        health.Add(new PluginHealthDto
        {
            PluginName = "Azure Compute (ARM)",
            Status = _azureVmExecutor.IsLiveArmConfigured ? "Healthy" : "Simulated"
        });

        return health;
    }

    public WorkflowAnalyticsDto GetWorkflowAnalytics()
    {
        var issueCount = _issueRepository.GetIssueCount();
        var pocCount = _pocRepository.GetPocCount();
        var weekendCount = _weekendRepository.GetWeekendExclusionCount();
        var vmCount = _azureVmRepository.GetActionCount();
        var aribaCount = _aribaRepository.GetRequisitionCount();
        var total = issueCount + pocCount + weekendCount + vmCount + aribaCount;

        if (total == 0)
        {
            return new WorkflowAnalyticsDto
            {
                TotalRequests = 0,
                MostUsedWorkflow = "None"
            };
        }

        var workflowCounts = new Dictionary<string, int>
        {
            ["Issue"] = issueCount,
            ["POC"] = pocCount,
            ["Weekend"] = weekendCount,
            ["Azure VM"] = vmCount,
            ["Ariba"] = aribaCount
        };

        return new WorkflowAnalyticsDto
        {
            TotalRequests = total,
            MostUsedWorkflow = workflowCounts.OrderByDescending(x => x.Value).First().Key,
            IssuePercentage = Math.Round(issueCount * 100.0 / total, 2),
            PocPercentage = Math.Round(pocCount * 100.0 / total, 2),
            WeekendPercentage = Math.Round(weekendCount * 100.0 / total, 2),
            AzureVmPercentage = Math.Round(vmCount * 100.0 / total, 2),
            AribaPercentage = Math.Round(aribaCount * 100.0 / total, 2)
        };
    }
}
