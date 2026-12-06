namespace EnterpriseAssistant.Web.Services;

using System;
using System.Collections.Generic;

/// <summary>
/// Builds Microsoft Teams Adaptive Card v1.5 payloads for bot responses.
/// </summary>
public sealed class AdaptiveCardBuilder
{
    public object BuildResponseCard(string title, string body, string requestedBy)
    {
        return new
        {
            contentType = "application/vnd.microsoft.card.adaptive",
            content = new Dictionary<string, object>
            {
                ["$schema"] = "http://adaptivecards.io/schemas/adaptive-card.json",
                ["type"] = "AdaptiveCard",
                ["version"] = "1.5",
                ["body"] = new object[]
                {
                    new
                    {
                        type = "TextBlock",
                        text = title,
                        weight = "Bolder",
                        size = "Medium",
                        wrap = true
                    },
                    new
                    {
                        type = "TextBlock",
                        text = body,
                        wrap = true,
                        spacing = "Small"
                    },
                    new
                    {
                        type = "FactSet",
                        facts = new[]
                        {
                            new { title = "User", value = string.IsNullOrWhiteSpace(requestedBy) ? "Teams User" : requestedBy },
                            new { title = "Timestamp (UTC)", value = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm") }
                        }
                    }
                }
            }
        };
    }
}
