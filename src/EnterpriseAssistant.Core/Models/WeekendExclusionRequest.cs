namespace EnterpriseAssistant.Core.Models;

using System.ComponentModel.DataAnnotations;

/// <summary>
/// Represents a request for a weekend exclusion.
/// </summary>
public sealed class WeekendExclusionRequest
{
    [StringLength(100, ErrorMessage = "Change Request cannot exceed 100 characters.")]
    public string ChangeRequest { get; init; } = string.Empty;

    [RegularExpression("^$|^\\d{4}-\\d{2}-\\d{2}$", ErrorMessage = "WeekendDate must be in YYYY-MM-DD format.")]
    public string WeekendDate { get; init; } = string.Empty;

    [StringLength(2000, ErrorMessage = "Justification cannot exceed 2000 characters.")]
    public string Justification { get; init; } = string.Empty;

    [Required(ErrorMessage = "Application name is required.")]
    [StringLength(150, MinimumLength = 2, ErrorMessage = "Application name must be between 2 and 150 characters.")]
    public string ApplicationName { get; init; } = string.Empty;
}
