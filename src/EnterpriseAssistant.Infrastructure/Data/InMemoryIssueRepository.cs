namespace EnterpriseAssistant.Infrastructure.Data;

using EnterpriseAssistant.Core.Interfaces;
using EnterpriseAssistant.Core.Models;
using System;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// Thread-safe in-memory storage for issue workflow entities.
/// </summary>
public sealed class InMemoryIssueRepository : IIssueRepository
{
    private readonly object _lock = new();
    private readonly List<IssueResponse> _issues = new();

    public IssueResponse CreateIssue(IssueRequest request, string createdById, string createdByName)
    {
        var issue = new IssueResponse
        {
            Id = Guid.NewGuid().ToString(),
            Title = request.Title.Trim(),
            Description = request.Description.Trim(),
            Priority = string.IsNullOrWhiteSpace(request.Priority) ? "Medium" : request.Priority.Trim(),
            Status = "Open",
            CreatedById = createdById,
            CreatedBy = string.IsNullOrWhiteSpace(createdByName) ? createdById : createdByName,
            CreatedDate = DateTime.UtcNow
        };

        lock (_lock)
        {
            _issues.Add(issue);
        }

        return issue;
    }

    public IssueResponse? GetIssueById(string id)
    {
        lock (_lock)
        {
            return _issues.FirstOrDefault(i => i.Id.Equals(id, StringComparison.OrdinalIgnoreCase));
        }
    }

    public IReadOnlyList<IssueResponse> GetIssuesByCreatorId(string createdById)
    {
        lock (_lock)
        {
            return _issues
                .Where(i => i.CreatedById.Equals(createdById, StringComparison.OrdinalIgnoreCase))
                .OrderByDescending(i => i.CreatedDate)
                .ToList();
        }
    }

    public int GetIssueCount()
    {
        lock (_lock)
        {
            return _issues.Count;
        }
    }

    public IReadOnlyList<IssueResponse> GetAll()
    {
        lock (_lock)
        {
            return _issues.ToList();
        }
    }
}
