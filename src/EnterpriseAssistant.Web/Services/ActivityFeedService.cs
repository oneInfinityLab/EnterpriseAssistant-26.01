namespace EnterpriseAssistant.Web.Services;

using System;
using System.Collections.Generic;
using System.Linq;
using EnterpriseAssistant.Core.Interfaces;
using EnterpriseAssistant.Core.Models.Dashboard;

/// <summary>
/// Thread-safe in-memory activity feed service for operational monitoring.
/// </summary>
public sealed class ActivityFeedService : IActivityFeedService
{
    private const int MaxStoredActivities = 50;
    private readonly object _lock = new();
    private readonly List<ActivityFeedItemDto> _activities = new();

    public void AddActivity(string message)
    {
        if (string.IsNullOrWhiteSpace(message))
        {
            return;
        }

        lock (_lock)
        {
            _activities.Add(new ActivityFeedItemDto
            {
                Timestamp = DateTime.UtcNow,
                Message = message.Trim()
            });

            while (_activities.Count > MaxStoredActivities)
            {
                _activities.RemoveAt(0);
            }
        }
    }

    public IReadOnlyList<ActivityFeedItemDto> GetActivities()
    {
        lock (_lock)
        {
            return _activities
                .AsEnumerable()
                .Reverse()
                .Take(20)
                .ToList();
        }
    }
}
