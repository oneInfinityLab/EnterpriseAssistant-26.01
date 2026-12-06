namespace EnterpriseAssistant.Infrastructure.Authentication;

using System;
using System.Security.Claims;

/// <summary>
/// Extracts normalized user identity claims from Microsoft Entra ID (v1/v2)
/// or local development principals.
/// </summary>
public sealed class UserContextService : IUserContextService
{
    public UserContext GetUserContext(ClaimsPrincipal user)
    {
        if (user is null)
        {
            throw new ArgumentNullException(nameof(user));
        }

        var userIdClaim = user.FindFirst("http://schemas.microsoft.com/identity/claims/objectidentifier")
            ?? user.FindFirst("oid")
            ?? user.FindFirst(ClaimTypes.NameIdentifier)
            ?? user.FindFirst("sub");

        var nameClaim = user.FindFirst(ClaimTypes.Name)
            ?? user.FindFirst("name")
            ?? user.FindFirst("preferred_username");

        var emailClaim = user.FindFirst(ClaimTypes.Email)
            ?? user.FindFirst("email")
            ?? user.FindFirst("preferred_username")
            ?? user.FindFirst(ClaimTypes.Upn)
            ?? user.FindFirst("upn");

        return new UserContext
        {
            UserId = userIdClaim?.Value ?? string.Empty,
            UserName = nameClaim?.Value ?? string.Empty,
            Email = emailClaim?.Value ?? string.Empty
        };
    }
}
