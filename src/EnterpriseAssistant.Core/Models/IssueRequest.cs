namespace EnterpriseAssistant.Core.Models;

using System.ComponentModel.DataAnnotations;

/// <summary>
/// Represents a request to create an issue.
/// </summary>
public sealed class IssueRequest
{
    [Required(ErrorMessage = "Issue title is required.")]
    [StringLength(200, MinimumLength = 3, ErrorMessage = "Title must be between 3 and 200 characters.")]
    public string Title { get; init; } = string.Empty;

    [StringLength(2000, ErrorMessage = "Description cannot exceed 2000 characters.")]
    public string Description { get; init; } = string.Empty;

    [Required]
    [RegularExpression("^(Low|Medium|High|Critical)$", ErrorMessage = "Priority must be Low, Medium, High, or Critical.")]
    public string Priority { get; init; } = "Medium";
}
