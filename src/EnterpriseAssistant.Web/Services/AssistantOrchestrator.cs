namespace EnterpriseAssistant.Web.Services;

using System;
using System.Linq;
using System.Security.Claims;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using EnterpriseAssistant.Core.Interfaces;
using EnterpriseAssistant.Core.Models;
using EnterpriseAssistant.Infrastructure.AI;
using EnterpriseAssistant.Infrastructure.Authentication;
using EnterpriseAssistant.Infrastructure.Configuration;
using EnterpriseAssistant.Plugins;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.ChatCompletion;
using Microsoft.SemanticKernel.Connectors.OpenAI;

/// <summary>
/// Central orchestrator coordinating conversation memory, plugin routing,
/// knowledge retrieval, and Semantic Kernel chat completion.
/// </summary>
public sealed class AssistantOrchestrator : IAssistantOrchestrator
{
    private readonly KernelFactory _kernelFactory;
    private readonly AzureOpenAIOptions _azureOpenAIOptions;
    private readonly KnowledgeSearchPlugin _knowledgeSearchPlugin;
    private readonly IConversationMemoryService _conversationMemoryService;
    private readonly IUserContextService _userContextService;
    private readonly PluginRegistry _pluginRegistry;
    private readonly WorkflowChatHandler _workflowChatHandler;
    private readonly ILogger<AssistantOrchestrator> _logger;

    private static readonly string[] KnowledgeSearchKeywords =
    {
        "knowledge",
        "search",
        "policy",
        "wiki",
        "document",
        "azure vm",
        "ariba",
        "issue",
        "poc",
        "weekend"
    };

    public AssistantOrchestrator(
        KernelFactory kernelFactory,
        IOptions<AzureOpenAIOptions> azureOpenAIOptions,
        KnowledgeSearchPlugin knowledgeSearchPlugin,
        IConversationMemoryService conversationMemoryService,
        IUserContextService userContextService,
        PluginRegistry pluginRegistry,
        IssuePlugin issuePlugin,
        PocPlugin pocPlugin,
        WeekendExclusionPlugin weekendExclusionPlugin,
        AzureVmPlugin azureVmPlugin,
        AribaPlugin aribaPlugin,
        IActivityFeedService activityFeedService,
        ILogger<AssistantOrchestrator> logger)
    {
        _kernelFactory = kernelFactory;
        _azureOpenAIOptions = azureOpenAIOptions.Value;
        _knowledgeSearchPlugin = knowledgeSearchPlugin;
        _conversationMemoryService = conversationMemoryService;
        _userContextService = userContextService;
        _pluginRegistry = pluginRegistry;
        _workflowChatHandler = new WorkflowChatHandler(
            issuePlugin,
            pocPlugin,
            weekendExclusionPlugin,
            azureVmPlugin,
            aribaPlugin,
            activityFeedService);
        _logger = logger;
    }

    public async Task<ChatResponse> ProcessMessageAsync(
        string message,
        string sessionId,
        ClaimsPrincipal user,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(message))
        {
            return new ChatResponse
            {
                Success = false,
                Message = "Message cannot be empty."
            };
        }

        var userContext = _userContextService.GetUserContext(user);
        var scopedSessionId = BuildScopedSessionId(userContext.UserId, sessionId);

        await StoreMessageAsync(scopedSessionId, "user", message);

        var demoMode =
            string.IsNullOrWhiteSpace(_azureOpenAIOptions.Endpoint) ||
            string.IsNullOrWhiteSpace(_azureOpenAIOptions.DeploymentName) ||
            string.IsNullOrWhiteSpace(_azureOpenAIOptions.ApiKey);

        try
        {
            var routedResponse = await AttemptPluginRoutingAsync(message, user);
            if (routedResponse is not null)
            {
                await StoreMessageAsync(scopedSessionId, "assistant", routedResponse.Message);
                return routedResponse;
            }

            var knowledgeResponse = await AttemptKnowledgeSearchAsync(message);
            if (knowledgeResponse is not null)
            {
                await StoreMessageAsync(scopedSessionId, "assistant", knowledgeResponse.Message);
                return knowledgeResponse;
            }

            string response;
            if (demoMode)
            {
                response = GetDemoResponse(message, userContext.UserName);
            }
            else
            {
                var kernel = _kernelFactory.CreateKernel();
                response = await InvokeKernelChatCompletionAsync(kernel, scopedSessionId, message, user, cancellationToken);
            }

            await StoreMessageAsync(scopedSessionId, "assistant", response);

            return new ChatResponse
            {
                Success = true,
                Message = response
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing chat message for user {UserId}", userContext.UserId);
            const string safeErrorMessage = "An unexpected error occurred while processing your request. Please try again.";
            await StoreMessageAsync(scopedSessionId, "assistant", safeErrorMessage);

            return new ChatResponse
            {
                Success = false,
                Message = safeErrorMessage
            };
        }
    }

    public async Task ClearSessionAsync(
        string sessionId,
        CancellationToken cancellationToken = default)
    {
        if (!string.IsNullOrWhiteSpace(sessionId))
        {
            await _conversationMemoryService.ClearConversationAsync(sessionId);
        }
    }

    private static string BuildScopedSessionId(string userId, string sessionId)
    {
        var safeUser = string.IsNullOrWhiteSpace(userId) ? "anonymous" : userId;
        var safeSession = string.IsNullOrWhiteSpace(sessionId) ? "default" : sessionId.Trim();
        return $"{safeUser}:{safeSession}";
    }

    private Task StoreMessageAsync(string sessionId, string role, string content)
    {
        var msg = new ConversationMessage
        {
            Role = role,
            Content = content,
            Timestamp = DateTime.UtcNow
        };

        return _conversationMemoryService.AddMessageAsync(sessionId, msg);
    }

    private string GetDemoResponse(string message, string userName)
    {
        var lower = message.ToLowerInvariant();
        var displayName = string.IsNullOrWhiteSpace(userName) ? "there" : userName;

        if (lower.Contains("azure"))
        {
            return "Azure VM operations are scheduled for V2. You can search Azure VM runbooks via Knowledge Search in the meantime.";
        }

        if (lower.Contains("ariba"))
        {
            return "Ariba operations are scheduled for V3. You can search Ariba policies via Knowledge Search in the meantime.";
        }

        return $"Hello {displayName}!\n\n" +
               "I can help you with:\n" +
               "• Search knowledge (e.g., \"search vpn policy\")\n" +
               "• Create or view issues (\"create issue VPN timeout\", \"my issues\")\n" +
               "• Submit or view POCs (\"create poc Contoso AI\", \"my pocs\")\n" +
               "• Submit or view weekend exclusions (\"create weekend BillingApp\", \"my weekend\")\n\n" +
               "Running in Local Demo Mode (Azure OpenAI not configured).";
    }

    private async Task<ChatResponse?> AttemptKnowledgeSearchAsync(string message)
    {
        var lowerMessage = message.ToLowerInvariant();

        var matchedKeyword = KnowledgeSearchKeywords
            .FirstOrDefault(keyword => lowerMessage.Contains(keyword));

        if (string.IsNullOrEmpty(matchedKeyword))
        {
            return null;
        }

        var query = lowerMessage
            .Replace("search knowledge", string.Empty, StringComparison.OrdinalIgnoreCase)
            .Replace("knowledge search", string.Empty, StringComparison.OrdinalIgnoreCase)
            .Replace("search", string.Empty, StringComparison.OrdinalIgnoreCase)
            .Trim();

        if (string.IsNullOrWhiteSpace(query))
        {
            query = matchedKeyword;
        }

        var searchResult = await _knowledgeSearchPlugin.SearchKnowledge(query);
        if (!searchResult.Results.Any())
        {
            searchResult = await _knowledgeSearchPlugin.SearchKnowledge(matchedKeyword);
        }

        return FormatKnowledgeSearchResponse(searchResult);
    }

    private string? DiscoverPlugin(string message)
    {
        var words = message
            .ToLowerInvariant()
            .Split([' ', ',', '.', '?', '!'], StringSplitOptions.RemoveEmptyEntries);

        foreach (var word in words)
        {
            var plugin = _pluginRegistry.FindPlugin(word);
            if (plugin is not null)
            {
                return plugin.Name;
            }
        }

        return null;
    }

    private async Task<ChatResponse?> AttemptPluginRoutingAsync(string message, ClaimsPrincipal user)
    {
        var normalizedMessage = message.ToLowerInvariant();

        if (normalizedMessage.Contains("my issues"))
        {
            return _workflowChatHandler.GetMyIssues(user);
        }

        if (normalizedMessage.Contains("my pocs"))
        {
            return _workflowChatHandler.GetMyPocs(user);
        }

        if (normalizedMessage.Contains("my weekend"))
        {
            return _workflowChatHandler.GetMyWeekendExclusions(user);
        }

        if (normalizedMessage.Contains("my vm") || normalizedMessage.Contains("my azure vm"))
        {
            return _workflowChatHandler.GetMyAzureVmActions(user);
        }

        if (normalizedMessage.StartsWith("approve vm "))
        {
            return await _workflowChatHandler.ApproveAzureVmFromChatAsync(message, user);
        }

        if (normalizedMessage.Contains("my ariba"))
        {
            return _workflowChatHandler.GetMyAribaRequisitions(user);
        }

        if (normalizedMessage.StartsWith("create ariba "))
        {
            return _workflowChatHandler.CreateAribaFromChat(message, user);
        }

        if (normalizedMessage.StartsWith("start vm ") ||
            normalizedMessage.StartsWith("stop vm ") ||
            normalizedMessage.StartsWith("restart vm ") ||
            normalizedMessage.StartsWith("status vm "))
        {
            return await _workflowChatHandler.ExecuteAzureVmFromChatAsync(message, user);
        }

        var discoveredPlugin = DiscoverPlugin(message);
        if (string.IsNullOrWhiteSpace(discoveredPlugin))
        {
            return null;
        }

        var plugin = _pluginRegistry.GetPlugin(discoveredPlugin);
        if (plugin is null)
        {
            return null;
        }

        if (plugin.Name == nameof(KnowledgeSearchPlugin))
        {
            return await AttemptKnowledgeSearchAsync(message);
        }

        if (plugin.Name == nameof(IssuePlugin) && normalizedMessage.Contains("create"))
        {
            return _workflowChatHandler.CreateIssueFromChat(message, user);
        }

        if (plugin.Name == nameof(PocPlugin) && normalizedMessage.Contains("create"))
        {
            return _workflowChatHandler.CreatePocFromChat(message, user);
        }

        if (plugin.Name == nameof(WeekendExclusionPlugin) && normalizedMessage.Contains("create"))
        {
            return _workflowChatHandler.CreateWeekendExclusionFromChat(message, user);
        }

        var response =
            $"{plugin.Name} available.\n\n" +
            $"Purpose: {plugin.Description}\n" +
            $"Keywords: {string.Join(", ", plugin.Keywords)}";

        return new ChatResponse
        {
            Success = true,
            Message = response
        };
    }

    private static ChatResponse FormatKnowledgeSearchResponse(KnowledgeSearchResult searchResult)
    {
        var documentsList = searchResult.Results.ToList();
        if (!documentsList.Any())
        {
            return new ChatResponse
            {
                Success = true,
                Message = $"No knowledge documents found for '{searchResult.Query}'."
            };
        }

        var sb = new StringBuilder();
        sb.AppendLine($"Found {documentsList.Count} knowledge document(s) for '{searchResult.Query}':");
        sb.AppendLine();

        foreach (var doc in documentsList)
        {
            sb.AppendLine($"📄 {doc.Title} [{doc.Category}]");
            sb.AppendLine(doc.Content);
            sb.AppendLine();
        }

        return new ChatResponse { Success = true, Message = sb.ToString().TrimEnd() };
    }

    private async Task<string> InvokeKernelChatCompletionAsync(
        Kernel kernel,
        string scopedSessionId,
        string message,
        ClaimsPrincipal user,
        CancellationToken cancellationToken)
    {
        var toolset = _workflowChatHandler.CreateToolset(user, _knowledgeSearchPlugin);

        kernel.Plugins.AddFromObject(toolset, "EnterpriseOps");

        var chatService = kernel.GetRequiredService<IChatCompletionService>();
        var history = new ChatHistory(
            "You are Enterprise Assistant, a concise, secure enterprise operations copilot. " +
            "Use the registered EnterpriseOps tools to search knowledge or execute user-requested workflows.");

        var conversation = await _conversationMemoryService.GetConversationAsync(scopedSessionId);
        if (conversation is not null)
        {
            foreach (var turn in conversation.Messages.TakeLast(10))
            {
                if (turn.Role.Equals("assistant", StringComparison.OrdinalIgnoreCase))
                {
                    history.AddAssistantMessage(turn.Content);
                }
                else
                {
                    history.AddUserMessage(turn.Content);
                }
            }
        }
        else
        {
            history.AddUserMessage(message);
        }

        var settings = new OpenAIPromptExecutionSettings
        {
            FunctionChoiceBehavior = FunctionChoiceBehavior.Auto()
        };

        var reply = await chatService.GetChatMessageContentAsync(
            history,
            executionSettings: settings,
            kernel: kernel,
            cancellationToken: cancellationToken);

        return string.IsNullOrWhiteSpace(reply.Content)
            ? "I did not receive a response from the language model. Please try again."
            : reply.Content;
    }
}
