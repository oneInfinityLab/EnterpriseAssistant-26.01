namespace EnterpriseAssistant.Infrastructure.Data;

using EnterpriseAssistant.Core.Interfaces;
using EnterpriseAssistant.Core.Models;
using System;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// Thread-safe in-memory storage for weekend exclusion requests.
/// </summary>
public sealed class InMemoryWeekendExclusionRepository : IWeekendExclusionRepository
{
    private readonly object _lock = new();
    private readonly List<WeekendExclusionResponse> _exclusions = new();

    public WeekendExclusionResponse CreateWeekendExclusion(
        WeekendExclusionRequest request,
        string requestedById,
        string requestedByName)
    {
        var exclusion = new WeekendExclusionResponse
        {
            Id = Guid.NewGuid().ToString(),
            ApplicationName = request.ApplicationName.Trim(),
            ChangeRequest = request.ChangeRequest.Trim(),
            WeekendDate = request.WeekendDate.Trim(),
            Justification = request.Justification.Trim(),
            Status = "Pending",
            RequestedById = requestedById,
            RequestedBy = string.IsNullOrWhiteSpace(requestedByName) ? requestedById : requestedByName,
            RequestedDate = DateTime.UtcNow
        };

        lock (_lock)
        {
            _exclusions.Add(exclusion);
        }

        return exclusion;
    }

    public IReadOnlyList<WeekendExclusionResponse> GetWeekendExclusions()
    {
        lock (_lock)
        {
            return _exclusions.ToList();
        }
    }

    public IReadOnlyList<WeekendExclusionResponse> GetWeekendExclusionsByRequesterId(string requestedById)
    {
        lock (_lock)
        {
            return _exclusions
                .Where(e => e.RequestedById.Equals(requestedById, StringComparison.OrdinalIgnoreCase))
                .OrderByDescending(e => e.RequestedDate)
                .ToList();
        }
    }

    public int GetWeekendExclusionCount()
    {
        lock (_lock)
        {
            return _exclusions.Count;
        }
    }

    public IReadOnlyList<WeekendExclusionResponse> GetAll()
    {
        lock (_lock)
        {
            return _exclusions.ToList();
        }
    }
}
