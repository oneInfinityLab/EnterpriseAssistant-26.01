namespace EnterpriseAssistant.Core.Interfaces;

using System.Collections.Generic;
using EnterpriseAssistant.Core.Models.Dashboard;

public interface IActivityFeedService
{
    void AddActivity(string message);
    IReadOnlyList<ActivityFeedItemDto> GetActivities();
}
