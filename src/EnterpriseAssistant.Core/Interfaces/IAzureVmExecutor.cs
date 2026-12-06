namespace EnterpriseAssistant.Core.Interfaces;

using System.Threading;
using System.Threading.Tasks;
using EnterpriseAssistant.Core.Models;

/// <summary>
/// Result of executing or gating an Azure VM operational command.
/// </summary>
public sealed record AzureVmExecutionResult(
    string Status,
    bool ExecutedLive,
    bool ApprovalRequired,
    string Detail);

/// <summary>
/// Abstraction over Azure Resource Manager VM compute operations with simulated fallback
/// when live Azure subscription / Managed Identity settings are absent.
/// </summary>
public interface IAzureVmExecutor
{
    bool IsLiveArmConfigured { get; }

    Task<AzureVmExecutionResult> ExecuteAsync(
        AzureVmActionRequest request,
        CancellationToken cancellationToken = default);
}
