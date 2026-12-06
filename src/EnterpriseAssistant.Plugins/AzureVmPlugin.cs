namespace EnterpriseAssistant.Plugins;

using System.Collections.Generic;
using System.Security.Claims;
using EnterpriseAssistant.Core.Interfaces;
using EnterpriseAssistant.Core.Models;
using EnterpriseAssistant.Infrastructure.Authentication;

/// <summary>
/// Azure VM lifecycle operations plugin (Status, Start, Stop, Restart).
/// </summary>
public sealed class AzureVmPlugin : IPlugin
{
    private readonly IAzureVmRepository _repository;
    private readonly IUserContextService _userContextService;

    public string Name => nameof(AzureVmPlugin);

    public string Description => "Checks status and queues Start, Stop, or Restart actions on Azure Virtual Machines.";

    public IReadOnlyList<string> Keywords => ["vm", "azurevm", "virtualmachine"];

    public AzureVmPlugin(IAzureVmRepository repository, IUserContextService userContextService)
    {
        _repository = repository;
        _userContextService = userContextService;
    }

    public AzureVmActionResponse ExecuteAction(AzureVmActionRequest request, ClaimsPrincipal user)
    {
        var userContext = _userContextService.GetUserContext(user);
        return _repository.CreateAction(request, userContext.UserId, userContext.UserName);
    }

    public IReadOnlyList<AzureVmActionResponse> GetMyVmActions(ClaimsPrincipal user)
    {
        var userContext = _userContextService.GetUserContext(user);
        return _repository.GetActionsByRequesterId(userContext.UserId);
    }
}
