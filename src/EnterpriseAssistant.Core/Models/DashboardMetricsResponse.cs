namespace EnterpriseAssistant.Core.Models;

public sealed class DashboardMetricsResponse
{
    public int IssueCount { get; init; }
    public int PocCount { get; init; }
    public int WeekendExclusionCount { get; init; }
    public int AzureVmActionCount { get; init; }
    public int AribaRequisitionCount { get; init; }
}
