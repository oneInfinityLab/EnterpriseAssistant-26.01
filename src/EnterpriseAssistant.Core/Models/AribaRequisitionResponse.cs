namespace EnterpriseAssistant.Core.Models;

using System;

/// <summary>
/// Represents a persisted Ariba procurement requisition.
/// </summary>
public sealed class AribaRequisitionResponse
{
    public string Id { get; init; } = string.Empty;
    public string ItemDescription { get; init; } = string.Empty;
    public string Vendor { get; init; } = string.Empty;
    public decimal EstimatedCost { get; init; }
    public string CostCenter { get; init; } = string.Empty;
    public string Justification { get; init; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string RequestedById { get; init; } = string.Empty;
    public string RequestedBy { get; init; } = string.Empty;
    public DateTime RequestedDate { get; init; }
}
