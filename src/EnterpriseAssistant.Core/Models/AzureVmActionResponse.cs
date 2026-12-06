namespace EnterpriseAssistant.Core.Models;

using System;

/// <summary>
/// Represents the recorded result of an Azure VM operational action.
/// </summary>
public sealed class AzureVmActionResponse
{
    public string Id { get; init; } = string.Empty;
    public string VmName { get; init; } = string.Empty;
    public string ResourceGroup { get; init; } = string.Empty;
    public string Action { get; init; } = string.Empty;
    public string Status { get; init; } = string.Empty;
    public string Justification { get; init; } = string.Empty;
    public string RequestedById { get; init; } = string.Empty;
    public string RequestedBy { get; init; } = string.Empty;
    public DateTime RequestedDate { get; init; }
}
