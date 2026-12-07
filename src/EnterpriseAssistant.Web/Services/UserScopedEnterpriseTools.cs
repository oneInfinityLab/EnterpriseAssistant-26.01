namespace EnterpriseAssistant.Web.Services;

using System.ComponentModel;
using System.Linq;
using System.Security.Claims;
using System.Text;
using System.Threading.Tasks;
using EnterpriseAssistant.Core.Interfaces;
using EnterpriseAssistant.Core.Models;
using EnterpriseAssistant.Plugins;
using Microsoft.SemanticKernel;

/// <summary>
/// User-scoped Semantic Kernel toolset exposing enterprise workflows and knowledge search
/// via [KernelFunction] for automatic LLM function/tool calling.
/// </summary>
public sealed class UserScopedEnterpriseTools
{
    private readonly ClaimsPrincipal _user;
    private readonly IssuePlugin _issuePlugin;
    private readonly PocPlugin _pocPlugin;
    private readonly WeekendExclusionPlugin _weekendPlugin;
    private readonly AzureVmPlugin _azureVmPlugin;
    private readonly KnowledgeSearchPlugin _knowledgePlugin;
    private readonly IActivityFeedService _activityFeed;

    public UserScopedEnterpriseTools(
        ClaimsPrincipal user,
        IssuePlugin issuePlugin,
        PocPlugin pocPlugin,
        WeekendExclusionPlugin weekendPlugin,
        AzureVmPlugin azureVmPlugin,
        KnowledgeSearchPlugin knowledgePlugin,
        IActivityFeedService activityFeed)
    {
        _user = user;
        _issuePlugin = issuePlugin;
        _pocPlugin = pocPlugin;
        _weekendPlugin = weekendPlugin;
        _azureVmPlugin = azureVmPlugin;
        _knowledgePlugin = knowledgePlugin;
        _activityFeed = activityFeed;
    }

    [KernelFunction("create_issue")]
    [Description("Creates a new enterprise support issue for the authenticated user.")]
    public string CreateIssue(
        [Description("Short descriptive title of the issue")] string title,
        [Description("Detailed impact and reproduction steps")] string description = "",
        [Description("Priority level: Low, Medium, High, or Critical")] string priority = "Medium")
    {
        var result = _issuePlugin.CreateIssue(new IssueRequest
        {
            Title = title,
            Description = description,
            Priority = priority
        }, _user);

        _activityFeed.AddActivity($"[SK Tool] Issue Created - {result.Title}");
        return $"Created Issue #{result.Id[..8]}: {result.Title} (Priority: {result.Priority}, Status: {result.Status})";
    }

    [KernelFunction("get_my_issues")]
    [Description("Retrieves support issues created by the authenticated user.")]
    public string GetMyIssues()
    {
        var issues = _issuePlugin.GetMyIssues(_user);
        if (!issues.Any()) return "No issues found for your account.";

        var sb = new StringBuilder();
        foreach (var i in issues)
        {
            sb.AppendLine($"#{i.Id[..8]} [{i.Priority}] {i.Title} ({i.Status})");
        }
        return sb.ToString().TrimEnd();
    }

    [KernelFunction("create_poc")]
    [Description("Submits a Proof of Concept (POC) request for presales or engineering review.")]
    public string CreatePoc(
        [Description("Title of the POC")] string title,
        [Description("Customer or business unit name")] string customer = "",
        [Description("Business justification and expected outcomes")] string businessJustification = "")
    {
        var result = _pocPlugin.CreatePoc(new PocRequest
        {
            Title = title,
            Customer = customer,
            BusinessJustification = businessJustification
        }, _user);

        _activityFeed.AddActivity($"[SK Tool] POC Submitted - {result.Title}");
        return $"Submitted POC #{result.Id[..8]}: {result.Title} (Status: {result.Status})";
    }

    [KernelFunction("get_my_pocs")]
    [Description("Retrieves Proof of Concept requests submitted by the authenticated user.")]
    public string GetMyPocs()
    {
        var pocs = _pocPlugin.GetMyPocs(_user);
        if (!pocs.Any()) return "No POC requests found for your account.";

        var sb = new StringBuilder();
        foreach (var p in pocs)
        {
            sb.AppendLine($"#{p.Id[..8]} {p.Title} ({p.Status})");
        }
        return sb.ToString().TrimEnd();
    }

    [KernelFunction("create_weekend_exclusion")]
    [Description("Submits a weekend change-freeze exclusion request for an application deployment.")]
    public string CreateWeekendExclusion(
        [Description("Target application name")] string applicationName,
        [Description("Change Request number, e.g. CHG0048291")] string changeRequest = "",
        [Description("Target weekend date in YYYY-MM-DD format")] string weekendDate = "",
        [Description("Reason deployment cannot wait until Monday")] string justification = "")
    {
        var result = _weekendPlugin.CreateWeekendExclusion(new WeekendExclusionRequest
        {
            ApplicationName = applicationName,
            ChangeRequest = changeRequest,
            WeekendDate = weekendDate,
            Justification = justification
        }, _user);

        _activityFeed.AddActivity($"[SK Tool] Weekend Exclusion Submitted - {result.ApplicationName}");
        return $"Submitted Weekend Exclusion #{result.Id[..8]} for {result.ApplicationName} (Status: {result.Status})";
    }

    [KernelFunction("execute_azure_vm_action")]
    [Description("Checks status or queues Start, Stop, or Restart on an Azure Virtual Machine.")]
    public async Task<string> ExecuteAzureVmActionAsync(
        [Description("Azure VM name")] string vmName,
        [Description("Action to perform: Status, Start, Stop, or Restart")] string action = "Status",
        [Description("Azure resource group name")] string resourceGroup = "rg-enterprise-prod",
        [Description("Operational justification")] string justification = "")
    {
        var result = await _azureVmPlugin.ExecuteActionAsync(new AzureVmActionRequest
        {
            VmName = vmName,
            Action = action,
            ResourceGroup = resourceGroup,
            Justification = justification
        }, _user);

        _activityFeed.AddActivity($"[SK Tool] Azure VM {result.Action} - {result.VmName}");
        return $"Azure VM Action #{result.Id[..8]}: {result.Action} on {result.VmName} ({result.Status})";
    }

    [KernelFunction("search_enterprise_knowledge")]
    [Description("Searches enterprise runbooks, policies, and operational knowledge documents.")]
    public async Task<string> SearchKnowledgeAsync(
        [Description("Search keywords or question")] string query)
    {
        var result = await _knowledgePlugin.SearchKnowledge(query);
        if (!result.Results.Any()) return $"No knowledge documents found for '{query}'.";

        var sb = new StringBuilder();
        foreach (var doc in result.Results)
        {
            sb.AppendLine($"{doc.Title} [{doc.Category}]: {doc.Content}");
        }
        return sb.ToString().TrimEnd();
    }
}
