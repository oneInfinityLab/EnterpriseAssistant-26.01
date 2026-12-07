namespace EnterpriseAssistant.Core.Interfaces;

using System.Collections.Generic;
using EnterpriseAssistant.Core.Models;

public interface IAzureVmRepository
{
    AzureVmActionResponse CreateAction(
        AzureVmActionRequest request,
        string requestedById,
        string requestedByName,
        string? statusOverride = null);
    AzureVmActionResponse? GetActionByIdForRequester(string id, string requestedById);
    AzureVmActionResponse? UpdateActionStatus(string id, string requestedById, string newStatus);
    IReadOnlyList<AzureVmActionResponse> GetActionsByRequesterId(string requestedById);
    int GetActionCount();
    IReadOnlyList<AzureVmActionResponse> GetAll();
}
