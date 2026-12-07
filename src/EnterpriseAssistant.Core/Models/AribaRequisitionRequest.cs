namespace EnterpriseAssistant.Core.Models;

using System.ComponentModel.DataAnnotations;

/// <summary>
/// Represents an Ariba procurement requisition request.
/// Requests >= 5000 require manager approval; below 5000 are auto-approved.
/// </summary>
public sealed class AribaRequisitionRequest
{
    [Required(ErrorMessage = "Item description is required.")]
    [StringLength(200, MinimumLength = 3, ErrorMessage = "Item description must be between 3 and 200 characters.")]
    public string ItemDescription { get; init; } = string.Empty;

    [Required(ErrorMessage = "Vendor name is required.")]
    [StringLength(150, MinimumLength = 2, ErrorMessage = "Vendor name must be between 2 and 150 characters.")]
    public string Vendor { get; init; } = string.Empty;

    [Range(1, 10_000_000, ErrorMessage = "Estimated cost must be between 1 and 10,000,000.")]
    public decimal EstimatedCost { get; init; } = 2500m;

    [Required(ErrorMessage = "Cost center is required.")]
    [StringLength(50, MinimumLength = 2)]
    public string CostCenter { get; init; } = "CC-4100-IT";

    [StringLength(1000, ErrorMessage = "Justification cannot exceed 1000 characters.")]
    public string Justification { get; init; } = string.Empty;
}
