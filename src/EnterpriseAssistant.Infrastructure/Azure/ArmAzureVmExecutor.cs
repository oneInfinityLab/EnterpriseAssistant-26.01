namespace EnterpriseAssistant.Infrastructure.Cloud;

using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Azure;
using Azure.Identity;
using Azure.ResourceManager;
using Azure.ResourceManager.Compute;
using EnterpriseAssistant.Core.Interfaces;
using EnterpriseAssistant.Core.Models;
using EnterpriseAssistant.Infrastructure.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

/// <summary>
/// Executes Azure VM lifecycle actions via Azure Resource Manager (Managed Identity)
/// with an explicit approval gate for Stop/Restart and simulated fallback when Azure ARM is unconfigured.
/// </summary>
public sealed class ArmAzureVmExecutor : IAzureVmExecutor
{
    private readonly AzureComputeOptions _options;
    private readonly ILogger<ArmAzureVmExecutor> _logger;

    public ArmAzureVmExecutor(
        IOptions<AzureComputeOptions> options,
        ILogger<ArmAzureVmExecutor> logger)
    {
        _options = options.Value;
        _logger = logger;
    }

    public bool IsLiveArmConfigured =>
        _options.UseManagedIdentity &&
        !string.IsNullOrWhiteSpace(_options.SubscriptionId);

    public async Task<AzureVmExecutionResult> ExecuteAsync(
        AzureVmActionRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var action = request.Action.Trim();
        var isDestructive = action.Equals("Stop", StringComparison.OrdinalIgnoreCase) ||
                            action.Equals("Restart", StringComparison.OrdinalIgnoreCase);

        if (isDestructive && !request.Approved)
        {
            var queuedStatus = action.Equals("Stop", StringComparison.OrdinalIgnoreCase)
                ? "Stop Queued"
                : "Restart Queued";

            return new AzureVmExecutionResult(
                Status: queuedStatus,
                ExecutedLive: false,
                ApprovalRequired: true,
                Detail: $"Explicit approval is required before executing '{action}' on '{request.VmName}'.");
        }

        if (!IsLiveArmConfigured)
        {
            var simulatedStatus = action switch
            {
                "Status" => "Running (Simulated)",
                "Start" => "Start Queued",
                "Stop" => "Stop Executed (Simulated)",
                "Restart" => "Restart Executed (Simulated)",
                _ => "Queued"
            };

            return new AzureVmExecutionResult(
                Status: simulatedStatus,
                ExecutedLive: false,
                ApprovalRequired: false,
                Detail: "AzureCompute:SubscriptionId is not configured; executed in simulated mode.");
        }

        var resourceGroup = string.IsNullOrWhiteSpace(request.ResourceGroup)
            ? _options.DefaultResourceGroup
            : request.ResourceGroup.Trim();
        var vmName = request.VmName.Trim();

        var armClient = new ArmClient(new DefaultAzureCredential());
        var resourceId = VirtualMachineResource.CreateResourceIdentifier(
            _options.SubscriptionId.Trim(),
            resourceGroup,
            vmName);
        var vm = armClient.GetVirtualMachineResource(resourceId);

        _logger.LogInformation(
            "Executing live ARM VM action {Action} on {VmName} in {ResourceGroup}",
            action,
            vmName,
            resourceGroup);

        switch (action)
        {
            case "Status":
                var instanceView = await vm.InstanceViewAsync(cancellationToken);
                var powerState = instanceView.Value.Statuses?
                    .FirstOrDefault(s => s.Code?.StartsWith("PowerState/", StringComparison.OrdinalIgnoreCase) == true)?
                    .DisplayStatus ?? "Status Retrieved (ARM)";
                return new AzureVmExecutionResult(
                    Status: $"{powerState} (ARM)",
                    ExecutedLive: true,
                    ApprovalRequired: false,
                    Detail: "Queried live Azure Resource Manager instance view.");

            case "Start":
                await vm.PowerOnAsync(WaitUntil.Started, cancellationToken);
                return new AzureVmExecutionResult(
                    Status: "Start Initiated (ARM)",
                    ExecutedLive: true,
                    ApprovalRequired: false,
                    Detail: "Dispatched PowerOn via Azure Resource Manager.");

            case "Stop":
                await vm.DeallocateAsync(WaitUntil.Started, cancellationToken: cancellationToken);
                return new AzureVmExecutionResult(
                    Status: "Stop Initiated (ARM)",
                    ExecutedLive: true,
                    ApprovalRequired: false,
                    Detail: "Dispatched Deallocate via Azure Resource Manager after explicit approval.");

            case "Restart":
                await vm.RestartAsync(WaitUntil.Started, cancellationToken);
                return new AzureVmExecutionResult(
                    Status: "Restart Initiated (ARM)",
                    ExecutedLive: true,
                    ApprovalRequired: false,
                    Detail: "Dispatched Restart via Azure Resource Manager after explicit approval.");

            default:
                throw new InvalidOperationException($"Unsupported Azure VM action '{action}'.");
        }
    }
}
