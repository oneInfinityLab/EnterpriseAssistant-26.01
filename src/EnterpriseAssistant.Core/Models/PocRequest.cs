namespace EnterpriseAssistant.Core.Models;

using System.ComponentModel.DataAnnotations;

/// <summary>
/// Represents a request to submit a proof of concept.
/// </summary>
public sealed class PocRequest
{
    [Required(ErrorMessage = "POC title is required.")]
    [StringLength(200, MinimumLength = 3, ErrorMessage = "Title must be between 3 and 200 characters.")]
    public string Title { get; init; } = string.Empty;

    [StringLength(150, ErrorMessage = "Customer name cannot exceed 150 characters.")]
    public string Customer { get; init; } = string.Empty;

    [StringLength(2000, ErrorMessage = "Business justification cannot exceed 2000 characters.")]
    public string BusinessJustification { get; init; } = string.Empty;
}
