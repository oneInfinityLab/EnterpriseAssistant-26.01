namespace EnterpriseAssistant.Tests;

using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

public sealed class SecurityAndApiIntegrationTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public SecurityAndApiIntegrationTests(WebApplicationFactory<Program> factory)
    {
        var dbPath = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"ea-test-{System.Guid.NewGuid():N}.db");
        _factory = factory.WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Development");
            builder.UseSetting("Persistence:Provider", "Sqlite");
            builder.UseSetting("ConnectionStrings:DefaultConnection", $"Data Source={dbPath}");
        });
    }

    [Fact]
    public async Task Health_ReturnsHealthy_WithSecurityHeaders()
    {
        var client = _factory.CreateClient();
        var response = await client.GetAsync("/api/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("nosniff", response.Headers.GetValues("X-Content-Type-Options").First());
        Assert.Equal("DENY", response.Headers.GetValues("X-Frame-Options").First());
        Assert.True(response.Headers.Contains("Content-Security-Policy"));
        Assert.True(response.Headers.Contains("Referrer-Policy"));
    }

    [Fact]
    public async Task User_Endpoint_ReturnsAuthenticatedDemoUserInDevelopment()
    {
        var client = _factory.CreateClient();
        var response = await client.GetAsync("/api/user");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Demo User", json.GetProperty("userName").GetString());
        Assert.Equal("Development", json.GetProperty("environment").GetString());
    }

    [Fact]
    public async Task Workflow_CreateIssue_RejectsInvalidPayload_With400()
    {
        var client = _factory.CreateClient();
        var response = await client.PostAsJsonAsync("/api/workflow/issue", new
        {
            title = "ab",
            description = "too short title",
            priority = "InvalidPriority"
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Workflow_CreateIssue_Returns201_AndUpdatesDashboardSummary()
    {
        var client = _factory.CreateClient();
        var createResp = await client.PostAsJsonAsync("/api/workflow/issue", new
        {
            title = "Integration test VPN failure",
            description = "Automated integration test",
            priority = "High"
        });

        Assert.Equal(HttpStatusCode.Created, createResp.StatusCode);

        var summaryResp = await client.GetAsync("/api/dashboard/summary");
        Assert.Equal(HttpStatusCode.OK, summaryResp.StatusCode);

        var summary = await summaryResp.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(summary.GetProperty("metrics").GetProperty("issueCount").GetInt32() >= 1);
        Assert.Contains(
            summary.GetProperty("activityFeed").EnumerateArray(),
            item => item.GetProperty("message").GetString()!.Contains("Integration test VPN failure"));
    }

    [Fact]
    public async Task Chat_SearchCreateAndClearSession_WorksEndToEnd()
    {
        var client = _factory.CreateClient();
        const string sessionId = "integration-test-session";

        var searchResp = await client.PostAsJsonAsync("/api/chat", new
        {
            message = "search issue",
            sessionId
        });
        Assert.Equal(HttpStatusCode.OK, searchResp.StatusCode);
        var searchJson = await searchResp.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Contains("knowledge document", searchJson.GetProperty("response").GetString()!, System.StringComparison.OrdinalIgnoreCase);

        var createResp = await client.PostAsJsonAsync("/api/chat", new
        {
            message = "create issue Chat integration ticket",
            sessionId
        });
        Assert.Equal(HttpStatusCode.OK, createResp.StatusCode);
        var createJson = await createResp.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Contains("Issue Created", createJson.GetProperty("response").GetString()!);

        var clearResp = await client.DeleteAsync($"/api/chat/session/{sessionId}");
        Assert.Equal(HttpStatusCode.NoContent, clearResp.StatusCode);
    }

    [Fact]
    public async Task AntiforgeryToken_ReturnsNonEmptyToken()
    {
        var client = _factory.CreateClient();
        var resp = await client.GetAsync("/api/antiforgery/token");
        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);

        var json = await resp.Content.ReadFromJsonAsync<JsonElement>();
        Assert.False(string.IsNullOrWhiteSpace(json.GetProperty("token").GetString()));
    }

    [Fact]
    public async Task Workflow_AzureVmAction_PersistsToSqlite_AndUpdatesDashboard()
    {
        var client = _factory.CreateClient();
        var createResp = await client.PostAsJsonAsync("/api/workflow/azure-vm", new
        {
            vmName = "vm-erp-prod-01",
            resourceGroup = "rg-enterprise-prod",
            action = "Restart",
            justification = "Apply monthly security patch"
        });

        Assert.Equal(HttpStatusCode.Created, createResp.StatusCode);
        var created = await createResp.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Restart Queued", created.GetProperty("status").GetString());

        var summaryResp = await client.GetAsync("/api/dashboard/summary");
        Assert.Equal(HttpStatusCode.OK, summaryResp.StatusCode);
        var summary = await summaryResp.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(summary.GetProperty("metrics").GetProperty("azureVmActionCount").GetInt32() >= 1);
        Assert.Contains(
            summary.GetProperty("pluginHealth").EnumerateArray(),
            p => p.GetProperty("pluginName").GetString() == "AzureVmPlugin");
    }

    [Fact]
    public async Task Chat_AzureVmCommand_ExecutesAndRetrievesActions()
    {
        var client = _factory.CreateClient();
        var cmdResp = await client.PostAsJsonAsync("/api/chat", new
        {
            message = "start vm vm-analytics-02",
            sessionId = "vm-chat-session"
        });

        Assert.Equal(HttpStatusCode.OK, cmdResp.StatusCode);
        var cmdJson = await cmdResp.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Contains("Azure VM Action Recorded", cmdJson.GetProperty("response").GetString()!);

        var listResp = await client.PostAsJsonAsync("/api/chat", new
        {
            message = "my vms",
            sessionId = "vm-chat-session"
        });
        Assert.Equal(HttpStatusCode.OK, listResp.StatusCode);
        var listJson = await listResp.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Contains("vm-analytics-02", listJson.GetProperty("response").GetString()!);
    }

    [Fact]
    public async Task Workflow_AribaRequisition_EnforcesApprovalThreshold_AndPersistsToSqlite()
    {
        var client = _factory.CreateClient();

        // >= 5000 => PendingApproval
        var highResp = await client.PostAsJsonAsync("/api/workflow/ariba", new
        {
            itemDescription = "Enterprise GPU Cluster Reservation",
            vendor = "Azure Marketplace",
            estimatedCost = 12500,
            costCenter = "CC-4100-IT",
            justification = "Q4 AI workload scaling"
        });
        Assert.Equal(HttpStatusCode.Created, highResp.StatusCode);
        var highJson = await highResp.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("PendingApproval", highJson.GetProperty("status").GetString());
        var reqId = highJson.GetProperty("id").GetString()!;

        // Approve endpoint transitions to Approved
        var approveResp = await client.PostAsync($"/api/workflow/ariba/{reqId}/approve", null);
        Assert.Equal(HttpStatusCode.OK, approveResp.StatusCode);
        var approvedJson = await approveResp.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Approved", approvedJson.GetProperty("status").GetString());

        // < 5000 => AutoApproved
        var lowResp = await client.PostAsJsonAsync("/api/workflow/ariba", new
        {
            itemDescription = "Team Figma Licenses",
            vendor = "Figma Inc",
            estimatedCost = 1200,
            costCenter = "CC-4100-IT"
        });
        Assert.Equal(HttpStatusCode.Created, lowResp.StatusCode);
        var lowJson = await lowResp.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("AutoApproved", lowJson.GetProperty("status").GetString());
    }

    [Fact]
    public async Task Chat_AribaCommand_CreatesAndListsRequisitions()
    {
        var client = _factory.CreateClient();
        var createResp = await client.PostAsJsonAsync("/api/chat", new
        {
            message = "create ariba JetBrains Rider Licenses",
            sessionId = "ariba-chat-session"
        });
        Assert.Equal(HttpStatusCode.OK, createResp.StatusCode);
        var createJson = await createResp.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Contains("Ariba Requisition Submitted", createJson.GetProperty("response").GetString()!);

        var listResp = await client.PostAsJsonAsync("/api/chat", new
        {
            message = "my ariba",
            sessionId = "ariba-chat-session"
        });
        Assert.Equal(HttpStatusCode.OK, listResp.StatusCode);
        var listJson = await listResp.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Contains("JetBrains Rider Licenses", listJson.GetProperty("response").GetString()!);
    }
}
