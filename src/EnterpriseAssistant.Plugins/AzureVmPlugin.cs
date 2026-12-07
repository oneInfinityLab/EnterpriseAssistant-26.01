namespace EnterpriseAssistant.Plugins;

using System;
using System.Collections.Generic;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using EnterpriseAssistant.Core.Interfaces;
using EnterpriseAssistant.Core.Models;
using EnterpriseAssistant.Infrastructure.Authentication;

/// <summary>
/// Azure VM lifecycle operations plugin (Status, Start, Stop, Restart)
/// backed by <see cref="IAzureVmExecutor"/> with explicit approval gating for Stop/Restart.
/// </summary>
public sealed class AzureVmPlugin : IPlugin
{
    private readonly IAzureVmRepository _repository;
    private readonly IUserContextService _userContextService;
    private readonly IAzureVmExecutor _executor;

    public string Name => nameof(AzureVmPlugin);

    public string Description => "Checks status and executes approval-gated Start, Stop, or Restart actions on Azure Virtual Machines.";

    public IReadOnlyList<string> Keywords => ["vm", "azurevm", "virtualmachine"];

    public AzureVmPlugin(
        IAzureVmRepository repository,
        IUserContextService userContextService,
        IAzureVmExecutor executor)
    {
        _repository = repository;
        _userContextService = userContextService;
        _executor = executor;
    }

    public async Task<AzureVmActionResponse> ExecuteActionAsync(
        AzureVmActionRequest request,
        ClaimsPrincipal user,
        CancellationToken cancellationToken = default)
    {
        var userContext = _userContextService.GetUserContext(user);
        var execution = await _executor.ExecuteAsync(request, cancellationToken);
        return _repository.CreateAction(request, userContext.UserId, userContext.UserName, execution.Status);
    }

    public async Task<AzureVmActionResponse?> ApproveActionAsync(
        string id,
        ClaimsPrincipal user,
        CancellationToken cancellationToken = default)
    {
        var userContext = _userContextService.GetUserContext(user);
        var existing = _repository.GetActionByIdForRequester(id, userContext.UserId);
        if (existing is null)
        {
            return null;
        }

        if (!existing.Status.EndsWith("Queued", StringComparison.OrdinalIgnoreCase))
        {
            return existing;
        }

        var execution = await _executor.ExecuteAsync(
            new AzureVmActionRequest
            {
                VmName = existing.VmName,
                ResourceGroup = existing.ResourceGroup,
                Action = existing.Action,
                Justification = existing.Justification,
                Approved = true
            },
            cancellationToken);

        return _repository.UpdateActionStatus(existing.Id, userContext.UserId, execution.Status);
    }

    public IReadOnlyList<AzureVmActionResponse> GetMyVmActions(ClaimsPrincipal user)
    {
        var userContext = _userContextService.GetUserContext(user);
        return _repository.GetActionsByRequesterId(userContext.UserId);
    }
}
