namespace EnterpriseAssistant.Core.Interfaces;

using System.Collections.Generic;
using EnterpriseAssistant.Core.Models;

public interface IIssueRepository
{
    IssueResponse CreateIssue(IssueRequest request, string createdById, string createdByName);
    IssueResponse? GetIssueById(string id);
    IReadOnlyList<IssueResponse> GetIssuesByCreatorId(string createdById);
    int GetIssueCount();
    IReadOnlyList<IssueResponse> GetAll();
}
