namespace EnterpriseAssistant.Core.Interfaces;

using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using EnterpriseAssistant.Core.Models;

public interface IAssistantOrchestrator
{
    Task<ChatResponse> ProcessMessageAsync(
        string message,
        string sessionId,
        ClaimsPrincipal user,
        CancellationToken cancellationToken = default);

    Task ClearSessionAsync(
        string sessionId,
        CancellationToken cancellationToken = default);
}
