namespace EnterpriseAssistant.Plugins;

using System.Collections.Generic;
using EnterpriseAssistant.Core.Interfaces;

/// <summary>
/// Placeholder plugin reserved for V3 Ariba procurement operations.
/// </summary>
public sealed class AribaPlugin : IPlugin
{
    public string Name => nameof(AribaPlugin);

    public string Description => "Reserved for V3 Ariba procurement and approval operations.";

    public IReadOnlyList<string> Keywords => ["ariba", "procurement", "purchase order"];
}
