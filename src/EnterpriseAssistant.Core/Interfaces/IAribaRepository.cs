namespace EnterpriseAssistant.Core.Interfaces;

using System.Collections.Generic;
using EnterpriseAssistant.Core.Models;

public interface IAribaRepository
{
    AribaRequisitionResponse CreateRequisition(AribaRequisitionRequest request, string requestedById, string requestedByName);
    AribaRequisitionResponse? ApproveRequisition(string id);
    IReadOnlyList<AribaRequisitionResponse> GetRequisitionsByRequesterId(string requestedById);
    int GetRequisitionCount();
    IReadOnlyList<AribaRequisitionResponse> GetAll();
}
