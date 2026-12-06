namespace EnterpriseAssistant.Core.Models.Dashboard;

using System.Collections.Generic;

public sealed class DashboardSummaryDto
{
    public DashboardMetricsResponse Metrics { get; init; } = new();
    public WorkflowAnalyticsDto Analytics { get; init; } = new();
    public IReadOnlyList<RecentRequestDto> RecentRequests { get; init; } = [];
    public IReadOnlyList<PluginHealthDto> PluginHealth { get; init; } = [];
    public IReadOnlyList<ActivityFeedItemDto> ActivityFeed { get; init; } = [];
}
