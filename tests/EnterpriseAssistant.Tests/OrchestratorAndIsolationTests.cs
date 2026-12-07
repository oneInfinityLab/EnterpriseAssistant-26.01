namespace EnterpriseAssistant.Tests;

using System;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using EnterpriseAssistant.Core.Models;
using EnterpriseAssistant.Infrastructure.AI;
using EnterpriseAssistant.Infrastructure.Authentication;
using EnterpriseAssistant.Infrastructure.Cloud;
using EnterpriseAssistant.Infrastructure.Configuration;
using EnterpriseAssistant.Infrastructure.Data;
using EnterpriseAssistant.Infrastructure.Knowledge;
using EnterpriseAssistant.Infrastructure.Persistence;
using EnterpriseAssistant.Plugins;
using EnterpriseAssistant.Web.Services;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

public sealed class OrchestratorAndIsolationTests
{
    private static ClaimsPrincipal CreateUser(string oid, string name, string email)
    {
        var claims = new[]
        {
            new Claim("oid", oid),
            new Claim(ClaimTypes.Name, name),
            new Claim("preferred_username", email)
        };
        return new ClaimsPrincipal(new ClaimsIdentity(claims, "TestAuth"));
    }

    [Fact]
    public async Task Orchestrator_IsolatesUserWorkflows_ByImmutableUserId()
    {
        var options = Options.Create(new AzureOpenAIOptions());
        var kernelFactory = new KernelFactory(options);
        var userContext = new UserContextService();
        var issueRepo = new InMemoryIssueRepository();
        var pocRepo = new InMemoryPocRepository();
        var weekendRepo = new InMemoryWeekendExclusionRepository();
        var vmRepo = new InMemoryAzureVmRepository();
        var aribaRepo = new InMemoryAribaRepository();
        var vmExecutor = new ArmAzureVmExecutor(
            Options.Create(new AzureComputeOptions()),
            NullLogger<ArmAzureVmExecutor>.Instance);
        var activityFeed = new ActivityFeedService();
        var memory = new InMemoryConversationService();
        var knowledgePlugin = new KnowledgeSearchPlugin(new RagKnowledgeProvider());
        var issuePlugin = new IssuePlugin(issueRepo, userContext);
        var pocPlugin = new PocPlugin(pocRepo, userContext);
        var weekendPlugin = new WeekendExclusionPlugin(weekendRepo, userContext);
        var azureVmPlugin = new AzureVmPlugin(vmRepo, userContext, vmExecutor);
        var aribaPlugin = new AribaPlugin(aribaRepo, userContext);
        var registry = new PluginRegistry();
        registry.RegisterPlugin(knowledgePlugin);
        registry.RegisterPlugin(issuePlugin);
        registry.RegisterPlugin(pocPlugin);
        registry.RegisterPlugin(weekendPlugin);
        registry.RegisterPlugin(azureVmPlugin);
        registry.RegisterPlugin(aribaPlugin);

        var orchestrator = new AssistantOrchestrator(
            kernelFactory,
            options,
            knowledgePlugin,
            memory,
            userContext,
            registry,
            issuePlugin,
            pocPlugin,
            weekendPlugin,
            azureVmPlugin,
            aribaPlugin,
            activityFeed,
            NullLogger<AssistantOrchestrator>.Instance);

        var alice = CreateUser("oid-alice", "Alice", "alice@contoso.com");
        var bob = CreateUser("oid-bob", "Bob", "bob@contoso.com");

        var createResult = await orchestrator.ProcessMessageAsync("create issue Alice private VPN bug", "sess-a", alice);
        Assert.True(createResult.Success);
        Assert.Contains("Alice", createResult.Message);

        var aliceIssues = await orchestrator.ProcessMessageAsync("my issues", "sess-a", alice);
        Assert.Contains("Alice private VPN bug", aliceIssues.Message);

        var bobIssues = await orchestrator.ProcessMessageAsync("my issues", "sess-b", bob);
        Assert.Contains("No Issues found", bobIssues.Message);
        Assert.DoesNotContain("Alice private VPN bug", bobIssues.Message);
    }

    [Fact]
    public async Task InMemoryIssueRepository_IsThreadSafeUnderConcurrentWrites()
    {
        var repo = new InMemoryIssueRepository();
        var tasks = Enumerable.Range(0, 100).Select(i => Task.Run(() =>
            repo.CreateIssue(
                new IssueRequest { Title = $"Concurrent Issue {i}", Priority = "Medium" },
                $"user-{i % 5}",
                $"User {i % 5}")));

        await Task.WhenAll(tasks);

        Assert.Equal(100, repo.GetIssueCount());
        Assert.Equal(100, repo.GetAll().Count);
    }

    [Fact]
    public void UserContextService_SupportsEntraV2PreferredUsernameFallback()
    {
        var service = new UserContextService();
        var user = CreateUser("oid-123", "Priya Sharma", "priya.sharma@contoso.com");

        var ctx = service.GetUserContext(user);

        Assert.Equal("oid-123", ctx.UserId);
        Assert.Equal("Priya Sharma", ctx.UserName);
        Assert.Equal("priya.sharma@contoso.com", ctx.Email);
    }

    [Fact]
    public void DashboardService_SortsRecentRequestsChronologically_AndReportsLivePluginHealth()
    {
        var issueRepo = new InMemoryIssueRepository();
        var pocRepo = new InMemoryPocRepository();
        var weekendRepo = new InMemoryWeekendExclusionRepository();
        var vmRepo = new InMemoryAzureVmRepository();
        var aribaRepo = new InMemoryAribaRepository();
        var activityFeed = new ActivityFeedService();
        var registry = new PluginRegistry();
        var userContext = new UserContextService();
        registry.RegisterPlugin(new IssuePlugin(issueRepo, userContext));
        registry.RegisterPlugin(new PocPlugin(pocRepo, userContext));

        var options = Options.Create(new AzureOpenAIOptions());
        var azureOpenAi = new AzureOpenAIService(new KernelFactory(options), options);
        var vmExecutor = new ArmAzureVmExecutor(
            Options.Create(new AzureComputeOptions()),
            NullLogger<ArmAzureVmExecutor>.Instance);
        var dashboard = new DashboardService(issueRepo, pocRepo, weekendRepo, vmRepo, aribaRepo, activityFeed, registry, azureOpenAi, vmExecutor);

        issueRepo.CreateIssue(new IssueRequest { Title = "First Issue" }, "u1", "User 1");
        System.Threading.Thread.Sleep(15);
        pocRepo.CreatePoc(new PocRequest { Title = "Latest POC" }, "u1", "User 1");

        var recent = dashboard.GetRecentRequests();
        Assert.Equal(2, recent.Count);
        Assert.Equal("Latest POC", recent[0].Title);
        Assert.Equal("First Issue", recent[1].Title);

        var health = dashboard.GetPluginHealth();
        Assert.Contains(health, p => p.PluginName == nameof(IssuePlugin) && p.Status == "Healthy");
        Assert.Contains(health, p => p.PluginName == "Azure OpenAI" && p.Status == "Demo Mode");
    }

    [Fact]
    public async Task RagKnowledgeProvider_RanksRelevantPolicyFirst_WithRagScore()
    {
        var rag = new RagKnowledgeProvider();
        var result = await rag.SearchAsync("ariba procurement approval threshold");

        Assert.NotEmpty(result.Results);
        Assert.Contains("Ariba", result.Results.First().Title);
        Assert.Contains("RAG Score", result.Results.First().Title);
    }
}
