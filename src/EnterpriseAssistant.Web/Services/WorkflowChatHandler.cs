namespace EnterpriseAssistant.Web.Services;

using System;
using System.Linq;
using System.Security.Claims;
using System.Text;
using System.Threading.Tasks;
using EnterpriseAssistant.Core.Interfaces;
using EnterpriseAssistant.Core.Models;
using EnterpriseAssistant.Plugins;

/// <summary>
/// Handles conversational workflow creation, retrieval, and Azure VM approval commands
/// on behalf of <see cref="AssistantOrchestrator"/>.
/// </summary>
internal sealed class WorkflowChatHandler
{
    private readonly IssuePlugin _issuePlugin;
    private readonly PocPlugin _pocPlugin;
    private readonly WeekendExclusionPlugin _weekendExclusionPlugin;
    private readonly AzureVmPlugin _azureVmPlugin;
    private readonly AribaPlugin _aribaPlugin;
    private readonly IActivityFeedService _activityFeedService;

    public WorkflowChatHandler(
        IssuePlugin issuePlugin,
        PocPlugin pocPlugin,
        WeekendExclusionPlugin weekendExclusionPlugin,
        AzureVmPlugin azureVmPlugin,
        AribaPlugin aribaPlugin,
        IActivityFeedService activityFeedService)
    {
        _issuePlugin = issuePlugin;
        _pocPlugin = pocPlugin;
        _weekendExclusionPlugin = weekendExclusionPlugin;
        _azureVmPlugin = azureVmPlugin;
        _aribaPlugin = aribaPlugin;
        _activityFeedService = activityFeedService;
    }

    public UserScopedEnterpriseTools CreateToolset(
        ClaimsPrincipal user,
        KnowledgeSearchPlugin knowledgeSearchPlugin) =>
        new(
            user,
            _issuePlugin,
            _pocPlugin,
            _weekendExclusionPlugin,
            _azureVmPlugin,
            knowledgeSearchPlugin,
            _activityFeedService);

    public ChatResponse CreateIssueFromChat(string message, ClaimsPrincipal user)
    {
        var title = message
            .Replace("create issue", string.Empty, StringComparison.OrdinalIgnoreCase)
            .Trim();

        if (string.IsNullOrWhiteSpace(title))
        {
            title = "Issue created from chat";
        }

        var result = _issuePlugin.CreateIssue(new IssueRequest
        {
            Title = title,
            Description = "Created from Enterprise Assistant chat.",
            Priority = "Medium"
        }, user);

        _activityFeedService.AddActivity($"Issue Created - {result.Title}");

        return new ChatResponse
        {
            Success = true,
            Message =
                $"Issue Created\n" +
                $"Id: {result.Id}\n" +
                $"Title: {result.Title}\n" +
                $"Priority: {result.Priority}\n" +
                $"Status: {result.Status}\n" +
                $"Created By: {result.CreatedBy}"
        };
    }

    public ChatResponse CreatePocFromChat(string message, ClaimsPrincipal user)
    {
        var title = message
            .Replace("create poc", string.Empty, StringComparison.OrdinalIgnoreCase)
            .Trim();

        if (string.IsNullOrWhiteSpace(title))
        {
            title = "POC created from chat";
        }

        var result = _pocPlugin.CreatePoc(new PocRequest
        {
            Title = title,
            BusinessJustification = "Created from Enterprise Assistant chat."
        }, user);

        _activityFeedService.AddActivity($"POC Submitted - {result.Title}");

        return new ChatResponse
        {
            Success = true,
            Message =
                $"POC Request Created\n" +
                $"Id: {result.Id}\n" +
                $"Title: {result.Title}\n" +
                $"Status: {result.Status}\n" +
                $"Requested By: {result.RequestedBy}"
        };
    }

    public ChatResponse CreateWeekendExclusionFromChat(string message, ClaimsPrincipal user)
    {
        var applicationName = message
            .Replace("create weekend", string.Empty, StringComparison.OrdinalIgnoreCase)
            .Trim();

        if (string.IsNullOrWhiteSpace(applicationName))
        {
            applicationName = "Weekend request created from chat";
        }

        var result = _weekendExclusionPlugin.CreateWeekendExclusion(new WeekendExclusionRequest
        {
            ApplicationName = applicationName
        }, user);

        _activityFeedService.AddActivity($"Weekend Exclusion Submitted - {result.ApplicationName}");

        return new ChatResponse
        {
            Success = true,
            Message =
                $"Weekend Exclusion Submitted\n" +
                $"Id: {result.Id}\n" +
                $"Application: {result.ApplicationName}\n" +
                $"Status: {result.Status}\n" +
                $"Requested By: {result.RequestedBy}"
        };
    }

    public ChatResponse GetMyIssues(ClaimsPrincipal user)
    {
        var results = _issuePlugin.GetMyIssues(user);
        if (!results.Any())
        {
            return new ChatResponse { Success = true, Message = "No Issues found for your account." };
        }

        var sb = new StringBuilder();
        sb.AppendLine($"My Issues ({results.Count})");
        sb.AppendLine();
        foreach (var issue in results)
        {
            sb.AppendLine($"• [{issue.Priority}] {issue.Title} ({issue.Status}) — ID: {issue.Id[..8]}");
        }

        return new ChatResponse { Success = true, Message = sb.ToString().TrimEnd() };
    }

    public async Task<ChatResponse> ExecuteAzureVmFromChatAsync(string message, ClaimsPrincipal user)
    {
        var parts = message.Trim().Split(' ', 3, StringSplitOptions.RemoveEmptyEntries);
        var rawAction = parts.Length > 0 ? parts[0] : "Status";
        var action = char.ToUpperInvariant(rawAction[0]) + rawAction[1..].ToLowerInvariant();
        var vmName = parts.Length >= 3 ? parts[2].Trim() : "vm-enterprise-01";

        var result = await _azureVmPlugin.ExecuteActionAsync(new AzureVmActionRequest
        {
            VmName = vmName,
            ResourceGroup = "rg-enterprise-prod",
            Action = action,
            Justification = "Initiated from Enterprise Assistant chat."
        }, user);

        _activityFeedService.AddActivity($"Azure VM {result.Action} - {result.VmName}");

        var approvalHint = (action.Equals("Stop", StringComparison.OrdinalIgnoreCase) ||
                            action.Equals("Restart", StringComparison.OrdinalIgnoreCase)) &&
                           result.Status.EndsWith("Queued", StringComparison.OrdinalIgnoreCase)
            ? $"\nApproval Gate: Explicit approval required before execution. Run 'approve vm {result.Id}'."
            : string.Empty;

        return new ChatResponse
        {
            Success = true,
            Message =
                $"Azure VM Action Recorded\n" +
                $"Id: {result.Id}\n" +
                $"VM: {result.VmName} ({result.ResourceGroup})\n" +
                $"Action: {result.Action} — Status: {result.Status}\n" +
                $"Requested By: {result.RequestedBy}" +
                approvalHint
        };
    }

    public async Task<ChatResponse> ApproveAzureVmFromChatAsync(string message, ClaimsPrincipal user)
    {
        var parts = message.Trim().Split(' ', 3, StringSplitOptions.RemoveEmptyEntries);
        var actionId = parts.Length >= 3 ? parts[2].Trim() : string.Empty;
        if (string.IsNullOrWhiteSpace(actionId))
        {
            return new ChatResponse
            {
                Success = false,
                Message = "Provide the VM action ID to approve, e.g., 'approve vm <action-id>'."
            };
        }

        var result = await _azureVmPlugin.ApproveActionAsync(actionId, user);
        if (result is null)
        {
            return new ChatResponse
            {
                Success = false,
                Message = $"No Azure VM action '{actionId}' found for your account."
            };
        }

        _activityFeedService.AddActivity($"Azure VM Approved ({result.Action}) - {result.VmName}");

        return new ChatResponse
        {
            Success = true,
            Message =
                $"Azure VM Action Approved\n" +
                $"Id: {result.Id}\n" +
                $"VM: {result.VmName} ({result.ResourceGroup})\n" +
                $"Action: {result.Action} — Status: {result.Status}"
        };
    }

    public ChatResponse GetMyAzureVmActions(ClaimsPrincipal user)
    {
        var results = _azureVmPlugin.GetMyVmActions(user);
        if (!results.Any())
        {
            return new ChatResponse { Success = true, Message = "No Azure VM actions found for your account." };
        }

        var sb = new StringBuilder();
        sb.AppendLine($"My Azure VM Actions ({results.Count})");
        sb.AppendLine();
        foreach (var item in results)
        {
            sb.AppendLine($"• [{item.Action}] {item.VmName} ({item.Status}) — ID: {item.Id[..8]}");
        }

        return new ChatResponse { Success = true, Message = sb.ToString().TrimEnd() };
    }

    public ChatResponse GetMyPocs(ClaimsPrincipal user)
    {
        var results = _pocPlugin.GetMyPocs(user);
        if (!results.Any())
        {
            return new ChatResponse { Success = true, Message = "No POC requests found for your account." };
        }

        var sb = new StringBuilder();
        sb.AppendLine($"My POCs ({results.Count})");
        sb.AppendLine();
        foreach (var poc in results)
        {
            sb.AppendLine($"• {poc.Title} ({poc.Status}) — ID: {poc.Id[..8]}");
        }

        return new ChatResponse { Success = true, Message = sb.ToString().TrimEnd() };
    }

    public ChatResponse GetMyWeekendExclusions(ClaimsPrincipal user)
    {
        var results = _weekendExclusionPlugin.GetWeekendExclusions(user);
        if (!results.Any())
        {
            return new ChatResponse { Success = true, Message = "No Weekend Exclusion requests found for your account." };
        }

        var sb = new StringBuilder();
        sb.AppendLine($"My Weekend Exclusions ({results.Count})");
        sb.AppendLine();
        foreach (var item in results)
        {
            sb.AppendLine($"• {item.ApplicationName} ({item.Status}) — ID: {item.Id[..8]}");
        }

        return new ChatResponse { Success = true, Message = sb.ToString().TrimEnd() };
    }

    public ChatResponse CreateAribaFromChat(string message, ClaimsPrincipal user)
    {
        var desc = message
            .Replace("create ariba", string.Empty, StringComparison.OrdinalIgnoreCase)
            .Trim();

        if (string.IsNullOrWhiteSpace(desc)) desc = "Software license renewal";

        var result = _aribaPlugin.CreateRequisition(new AribaRequisitionRequest
        {
            ItemDescription = desc,
            Vendor = "Enterprise Preferred Vendor",
            EstimatedCost = 2500m,
            CostCenter = "CC-4100-IT",
            Justification = "Created from Enterprise Assistant chat."
        }, user);

        _activityFeedService.AddActivity($"Ariba Requisition ({result.Status}) - {result.ItemDescription}");

        return new ChatResponse
        {
            Success = true,
            Message =
                $"Ariba Requisition Submitted\n" +
                $"Id: {result.Id}\n" +
                $"Item: {result.ItemDescription}\n" +
                $"Vendor: {result.Vendor}  •  Cost: ${result.EstimatedCost:N0}\n" +
                $"Status: {result.Status}  •  Requested By: {result.RequestedBy}"
        };
    }

    public ChatResponse GetMyAribaRequisitions(ClaimsPrincipal user)
    {
        var results = _aribaPlugin.GetMyRequisitions(user);
        if (!results.Any())
        {
            return new ChatResponse { Success = true, Message = "No Ariba requisitions found for your account." };
        }

        var sb = new StringBuilder();
        sb.AppendLine($"My Ariba Requisitions ({results.Count})");
        sb.AppendLine();
        foreach (var item in results)
        {
            sb.AppendLine($"• [{item.Status}] {item.ItemDescription} (${item.EstimatedCost:N0}) — ID: {item.Id[..8]}");
        }

        return new ChatResponse { Success = true, Message = sb.ToString().TrimEnd() };
    }
}
