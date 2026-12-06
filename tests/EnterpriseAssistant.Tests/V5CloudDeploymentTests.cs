namespace EnterpriseAssistant.Tests;

using System;
using System.IO;
using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Json;
using System.Threading.Tasks;
using EnterpriseAssistant.Core.Models;
using EnterpriseAssistant.Infrastructure.Cloud;
using EnterpriseAssistant.Infrastructure.Configuration;
using EnterpriseAssistant.Infrastructure.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

public sealed class V5CloudDeploymentTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public V5CloudDeploymentTests(WebApplicationFactory<Program> factory)
    {
        var dbPath = Path.Combine(Path.GetTempPath(), $"ea-v5-test-{Guid.NewGuid():N}.db");
        _factory = factory.WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Development");
            builder.UseSetting("Persistence:Provider", "Sqlite");
            builder.UseSetting("ConnectionStrings:DefaultConnection", $"Data Source={dbPath}");
        });
    }

    [Fact]
    public async Task ArmAzureVmExecutor_GatesStopAndRestart_WithoutExplicitApproval_EvenWhenSubscriptionConfigured()
    {
        var executor = new ArmAzureVmExecutor(
            Options.Create(new AzureComputeOptions
            {
                SubscriptionId = "00000000-0000-0000-0000-000000000001",
                UseManagedIdentity = true
            }),
            NullLogger<ArmAzureVmExecutor>.Instance);

        Assert.True(executor.IsLiveArmConfigured);

        var stopResult = await executor.ExecuteAsync(new AzureVmActionRequest
        {
            VmName = "vm-prod-01",
            ResourceGroup = "rg-prod",
            Action = "Stop",
            Approved = false
        });

        Assert.Equal("Stop Queued", stopResult.Status);
        Assert.True(stopResult.ApprovalRequired);
        Assert.False(stopResult.ExecutedLive);

        var restartResult = await executor.ExecuteAsync(new AzureVmActionRequest
        {
            VmName = "vm-prod-01",
            ResourceGroup = "rg-prod",
            Action = "Restart",
            Approved = false
        });

        Assert.Equal("Restart Queued", restartResult.Status);
        Assert.True(restartResult.ApprovalRequired);
        Assert.False(restartResult.ExecutedLive);
    }

    [Fact]
    public async Task ArmAzureVmExecutor_UsesSimulatedFallback_WhenSubscriptionUnconfigured()
    {
        var executor = new ArmAzureVmExecutor(
            Options.Create(new AzureComputeOptions()),
            NullLogger<ArmAzureVmExecutor>.Instance);

        Assert.False(executor.IsLiveArmConfigured);

        var statusResult = await executor.ExecuteAsync(new AzureVmActionRequest
        {
            VmName = "vm-prod-01",
            Action = "Status"
        });
        Assert.Equal("Running (Simulated)", statusResult.Status);
        Assert.False(statusResult.ExecutedLive);

        var approvedStop = await executor.ExecuteAsync(new AzureVmActionRequest
        {
            VmName = "vm-prod-01",
            Action = "Stop",
            Approved = true
        });
        Assert.Equal("Stop Executed (Simulated)", approvedStop.Status);
        Assert.False(approvedStop.ApprovalRequired);
        Assert.False(approvedStop.ExecutedLive);
    }

    [Fact]
    public void KeyVaultOptions_ValidatesHttpsUri_AndRejectsInsecureHttp()
    {
        Assert.False(KeyVaultOptions.TryValidateVaultUri(null, out var emptyUri));
        Assert.Null(emptyUri);

        Assert.True(KeyVaultOptions.TryValidateVaultUri("https://ea-prod-kv.vault.azure.net/", out var validUri));
        Assert.Equal("https://ea-prod-kv.vault.azure.net/", validUri!.ToString());

        Assert.Throws<InvalidOperationException>(() =>
            KeyVaultOptions.TryValidateVaultUri("http://ea-prod-kv.vault.azure.net/", out _));
    }

    [Theory]
    [InlineData("Sqlite", null)]
    [InlineData("SqlServer", "Server=tcp:ea.database.windows.net,1433;Database=ea;")]
    [InlineData("Npgsql", "Host=ea.postgres.database.azure.com;Database=ea;Username=ea")]
    [InlineData("Postgres", "Host=ea.postgres.database.azure.com;Database=ea;Username=ea")]
    public void DatabaseProviderExtensions_ConfiguresSupportedProviders(string provider, string? connectionString)
    {
        var builder = new DbContextOptionsBuilder<EnterpriseAssistantDbContext>();
        DatabaseProviderExtensions.ConfigureEnterpriseDatabaseOptions(builder, provider, connectionString);
        Assert.True(builder.IsConfigured);
    }

    [Theory]
    [InlineData("SqlServer", "")]
    [InlineData("Npgsql", null)]
    [InlineData("Oracle", "Data Source=orcl")]
    public void DatabaseProviderExtensions_RejectsMissingConnectionOrUnsupportedProvider(string provider, string? connectionString)
    {
        var builder = new DbContextOptionsBuilder<EnterpriseAssistantDbContext>();
        Assert.Throws<InvalidOperationException>(() =>
            DatabaseProviderExtensions.ConfigureEnterpriseDatabaseOptions(builder, provider, connectionString));
    }

    [Fact]
    public async Task Workflow_AzureVmStop_RequiresExplicitApproveEndpoint_ToExecute()
    {
        var client = _factory.CreateClient();
        var createResp = await client.PostAsJsonAsync("/api/workflow/azure-vm", new
        {
            vmName = "vm-finance-03",
            resourceGroup = "rg-enterprise-prod",
            action = "Stop",
            justification = "Scheduled maintenance window",
            approved = false
        });

        Assert.Equal(HttpStatusCode.Created, createResp.StatusCode);
        var created = await createResp.Content.ReadFromJsonAsync<JsonElement>();
        var id = created.GetProperty("id").GetString();
        Assert.Equal("Stop Queued", created.GetProperty("status").GetString());

        var approveResp = await client.PostAsync($"/api/workflow/azure-vm/{id}/approve", content: null);
        Assert.Equal(HttpStatusCode.OK, approveResp.StatusCode);
        var approved = await approveResp.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Stop Executed (Simulated)", approved.GetProperty("status").GetString());
    }

    [Fact]
    public async Task AzureVmPlugin_ApproveAction_EnforcesImmutableUserIsolation()
    {
        var repo = new InMemoryAzureVmRepository();
        var userContext = new EnterpriseAssistant.Infrastructure.Authentication.UserContextService();
        var executor = new ArmAzureVmExecutor(
            Options.Create(new AzureComputeOptions()),
            NullLogger<ArmAzureVmExecutor>.Instance);
        var plugin = new EnterpriseAssistant.Plugins.AzureVmPlugin(repo, userContext, executor);

        var alice = new ClaimsPrincipal(new ClaimsIdentity(
            [new Claim("oid", "oid-alice"), new Claim(ClaimTypes.Name, "Alice")],
            "TestAuth"));
        var bob = new ClaimsPrincipal(new ClaimsIdentity(
            [new Claim("oid", "oid-bob"), new Claim(ClaimTypes.Name, "Bob")],
            "TestAuth"));

        var queued = await plugin.ExecuteActionAsync(new AzureVmActionRequest
        {
            VmName = "vm-alice-01",
            ResourceGroup = "rg-prod",
            Action = "Restart",
            Approved = false
        }, alice);

        Assert.Equal("Restart Queued", queued.Status);

        var bobAttempt = await plugin.ApproveActionAsync(queued.Id, bob);
        Assert.Null(bobAttempt);

        var aliceApproved = await plugin.ApproveActionAsync(queued.Id, alice);
        Assert.NotNull(aliceApproved);
        Assert.Equal("Restart Executed (Simulated)", aliceApproved!.Status);
    }

    [Fact]
    public async Task ProductionEnvironment_FailsFast_WhenEntraIdMissing()
    {
        using var prodFactory = _factory.WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Production");
            builder.UseSetting("AzureAd:Instance", "");
            builder.UseSetting("AzureAd:TenantId", "");
            builder.UseSetting("AzureAd:ClientId", "");
        });

        Assert.Throws<InvalidOperationException>(() => prodFactory.CreateClient());
        await Task.CompletedTask;
    }

    [Fact]
    public void LinuxStaticRoot_HasLowercaseIndexHtml()
    {
        var repoRoot = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../.."));
        var webRoot = Path.Combine(repoRoot, "src", "EnterpriseAssistant.Web", "wwwroot");
        var files = Directory.GetFiles(webRoot);
        Assert.Contains(files, f => Path.GetFileName(f) == "index.html");
    }
}
