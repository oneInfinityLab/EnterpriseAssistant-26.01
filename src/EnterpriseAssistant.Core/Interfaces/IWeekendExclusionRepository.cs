namespace EnterpriseAssistant.Core.Interfaces;

using System.Collections.Generic;
using EnterpriseAssistant.Core.Models;

public interface IWeekendExclusionRepository
{
    WeekendExclusionResponse CreateWeekendExclusion(WeekendExclusionRequest request, string requestedById, string requestedByName);
    IReadOnlyList<WeekendExclusionResponse> GetWeekendExclusions();
    IReadOnlyList<WeekendExclusionResponse> GetWeekendExclusionsByRequesterId(string requestedById);
    int GetWeekendExclusionCount();
    IReadOnlyList<WeekendExclusionResponse> GetAll();
}
