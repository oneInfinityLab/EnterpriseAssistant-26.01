namespace EnterpriseAssistant.Core.Interfaces;

using System.Collections.Generic;
using EnterpriseAssistant.Core.Models;

public interface IAzureVmRepository
{
    AzureVmActionResponse CreateAction(AzureVmActionRequest request, string requestedById, string requestedByName);
    IReadOnlyList<AzureVmActionResponse> GetActionsByRequesterId(string requestedById);
    int GetActionCount();
    IReadOnlyList<AzureVmActionResponse> GetAll();
}
