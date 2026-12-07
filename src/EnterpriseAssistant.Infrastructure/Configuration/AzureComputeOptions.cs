namespace EnterpriseAssistant.Infrastructure.Configuration;

/// <summary>
/// Configuration options for live Azure Resource Manager VM compute operations.
/// </summary>
public sealed class AzureComputeOptions
{
    public string SubscriptionId { get; init; } = string.Empty;
    public string DefaultResourceGroup { get; init; } = "rg-enterprise-prod";
    public bool UseManagedIdentity { get; init; } = true;
}
