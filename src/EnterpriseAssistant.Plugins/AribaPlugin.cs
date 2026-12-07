namespace EnterpriseAssistant.Plugins;

using System.Collections.Generic;
using System.Security.Claims;
using EnterpriseAssistant.Core.Interfaces;
using EnterpriseAssistant.Core.Models;
using EnterpriseAssistant.Infrastructure.Authentication;

/// <summary>
/// SAP Ariba procurement plugin supporting approval-gated requisitions and history.
/// </summary>
public sealed class AribaPlugin : IPlugin
{
    private readonly IAribaRepository _repository;
    private readonly IUserContextService _userContextService;

    public string Name => nameof(AribaPlugin);

    public string Description => "Creates and tracks approval-gated SAP Ariba procurement requisitions.";

    public IReadOnlyList<string> Keywords => ["ariba", "procurement", "requisition", "purchase"];

    public AribaPlugin(IAribaRepository repository, IUserContextService userContextService)
    {
        _repository = repository;
        _userContextService = userContextService;
    }

    public AribaRequisitionResponse CreateRequisition(AribaRequisitionRequest request, ClaimsPrincipal user)
    {
        var userContext = _userContextService.GetUserContext(user);
        return _repository.CreateRequisition(request, userContext.UserId, userContext.UserName);
    }

    public AribaRequisitionResponse? ApproveRequisition(string id)
    {
        return _repository.ApproveRequisition(id);
    }

    public IReadOnlyList<AribaRequisitionResponse> GetMyRequisitions(ClaimsPrincipal user)
    {
        var userContext = _userContextService.GetUserContext(user);
        return _repository.GetRequisitionsByRequesterId(userContext.UserId);
    }
}
