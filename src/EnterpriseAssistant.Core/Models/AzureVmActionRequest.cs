namespace EnterpriseAssistant.Core.Models;

using System.ComponentModel.DataAnnotations;

/// <summary>
/// Represents a request to execute an Azure VM operational action.
/// </summary>
public sealed class AzureVmActionRequest
{
    [Required(ErrorMessage = "VM name is required.")]
    [StringLength(120, MinimumLength = 2, ErrorMessage = "VM name must be between 2 and 120 characters.")]
    public string VmName { get; init; } = string.Empty;

    [Required(ErrorMessage = "Resource group is required.")]
    [StringLength(120, MinimumLength = 2, ErrorMessage = "Resource group must be between 2 and 120 characters.")]
    public string ResourceGroup { get; init; } = "rg-enterprise-prod";

    [Required]
    [RegularExpression("^(Status|Start|Stop|Restart)$", ErrorMessage = "Action must be Status, Start, Stop, or Restart.")]
    public string Action { get; init; } = "Status";

    [StringLength(1000, ErrorMessage = "Justification cannot exceed 1000 characters.")]
    public string Justification { get; init; } = string.Empty;

    /// <summary>
    /// Explicit approval confirmation required before Stop or Restart actions execute against Azure ARM.
    /// </summary>
    public bool Approved { get; init; }
}
