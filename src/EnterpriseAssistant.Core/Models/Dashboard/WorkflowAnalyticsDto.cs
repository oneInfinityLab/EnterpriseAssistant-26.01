namespace EnterpriseAssistant.Core.Models.Dashboard;

public sealed class WorkflowAnalyticsDto
{
    public int TotalRequests { get; init; }
    public string MostUsedWorkflow { get; init; } = "None";
    public double IssuePercentage { get; init; }
    public double PocPercentage { get; init; }
    public double WeekendPercentage { get; init; }
    public double AzureVmPercentage { get; init; }
    public double AribaPercentage { get; init; }
}
