namespace EnterpriseAssistant.Core.Interfaces;

using System.Collections.Generic;
using EnterpriseAssistant.Core.Models;

public interface IPocRepository
{
    PocResponse CreatePoc(PocRequest request, string requestedById, string requestedByName);
    PocResponse? GetPocById(string id);
    IReadOnlyList<PocResponse> GetPocsByRequesterId(string requestedById);
    int GetPocCount();
    IReadOnlyList<PocResponse> GetAll();
}
