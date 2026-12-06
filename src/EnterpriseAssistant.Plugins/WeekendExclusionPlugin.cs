namespace EnterpriseAssistant.Plugins;

using EnterpriseAssistant.Core.Interfaces;
using EnterpriseAssistant.Core.Models;
using EnterpriseAssistant.Infrastructure.Authentication;
using EnterpriseAssistant.Infrastructure.Data;
using System.Collections.Generic;
using System.Security.Claims;

/// <summary>
/// Weekend exclusion workflow plugin. Handles submission and review of weekend exclusions.
/// </summary>
public sealed class WeekendExclusionPlugin : IPlugin
{
    private readonly InMemoryWeekendExclusionRepository _repository;
    private readonly IUserContextService _userContextService;

    public string Name => nameof(WeekendExclusionPlugin);

    public string Description =>
        "Creates and tracks weekend exclusion requests.";

    public IReadOnlyList<string> Keywords =>
    [
        "weekend",
        "change",
        "release",
        "deployment"
    ];

    public WeekendExclusionPlugin(InMemoryWeekendExclusionRepository repository, IUserContextService userContextService)
    {
        _repository = repository;
        _userContextService = userContextService;
    }

    public WeekendExclusionResponse CreateWeekendExclusion(WeekendExclusionRequest request, ClaimsPrincipal user)
    {
        var userContext = _userContextService.GetUserContext(user);
        return _repository.CreateWeekendExclusion(request, userContext.UserId, userContext.UserName);
    }

    public IReadOnlyList<WeekendExclusionResponse> GetWeekendExclusions(ClaimsPrincipal user)
    {
        var userContext = _userContextService.GetUserContext(user);
        return _repository.GetWeekendExclusionsByRequesterId(userContext.UserId);
    }
}
