namespace EnterpriseAssistant.Web.Controllers;

using System.Linq;
using EnterpriseAssistant.Core.Interfaces;
using EnterpriseAssistant.Plugins;
using EnterpriseAssistant.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.SemanticKernel;

[ApiController]
[Route("api/plugins")]
[Authorize]
public sealed class PluginsController : ControllerBase
{
    private readonly IssuePlugin _issuePlugin;
    private readonly PocPlugin _pocPlugin;
    private readonly WeekendExclusionPlugin _weekendPlugin;
    private readonly AzureVmPlugin _azureVmPlugin;
    private readonly KnowledgeSearchPlugin _knowledgePlugin;
    private readonly IActivityFeedService _activityFeed;

    public PluginsController(
        IssuePlugin issuePlugin,
        PocPlugin pocPlugin,
        WeekendExclusionPlugin weekendPlugin,
        AzureVmPlugin azureVmPlugin,
        KnowledgeSearchPlugin knowledgePlugin,
        IActivityFeedService activityFeed)
    {
        _issuePlugin = issuePlugin;
        _pocPlugin = pocPlugin;
        _weekendPlugin = weekendPlugin;
        _azureVmPlugin = azureVmPlugin;
        _knowledgePlugin = knowledgePlugin;
        _activityFeed = activityFeed;
    }

    /// <summary>
    /// Lists all Semantic Kernel [KernelFunction] tool schemas available for automatic LLM function calling.
    /// </summary>
    [HttpGet("tools")]
    public IActionResult GetKernelTools()
    {
        var toolset = new UserScopedEnterpriseTools(
            User,
            _issuePlugin,
            _pocPlugin,
            _weekendPlugin,
            _azureVmPlugin,
            _knowledgePlugin,
            _activityFeed);

        var plugin = KernelPluginFactory.CreateFromObject(toolset, "EnterpriseOps");

        var tools = plugin.Select(fn => new
        {
            plugin = plugin.Name,
            name = fn.Name,
            description = fn.Description,
            parameters = fn.Metadata.Parameters.Select(p => new
            {
                name = p.Name,
                description = p.Description,
                isRequired = p.IsRequired
            })
        }).ToList();

        return Ok(new
        {
            pluginName = plugin.Name,
            toolCount = tools.Count,
            tools
        });
    }
}
