namespace EnterpriseAssistant.Plugins;

using System.Collections.Generic;
using EnterpriseAssistant.Core.Interfaces;

/// <summary>
/// Placeholder plugin reserved for V2 Azure VM lifecycle operations.
/// </summary>
public sealed class AzureVmPlugin : IPlugin
{
    public string Name => nameof(AzureVmPlugin);

    public string Description => "Reserved for V2 Azure VM start/stop and diagnostic operations.";

    public IReadOnlyList<string> Keywords => ["azure vm", "virtual machine", "vm"];
}
