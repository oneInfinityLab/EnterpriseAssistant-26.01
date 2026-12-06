namespace EnterpriseAssistant.Infrastructure.AI;

using EnterpriseAssistant.Infrastructure.Configuration;
using Microsoft.Extensions.Options;
using Microsoft.SemanticKernel;

public sealed class KernelFactory
{
    private readonly AzureOpenAIOptions _options;

    public KernelFactory(IOptions<AzureOpenAIOptions> options)
    {
        _options = options.Value;
    }

    public Kernel CreateKernel()
    {
        var builder = Kernel.CreateBuilder();

        if (!string.IsNullOrWhiteSpace(_options.Endpoint) &&
            !string.IsNullOrWhiteSpace(_options.DeploymentName) &&
            !string.IsNullOrWhiteSpace(_options.ApiKey))
        {
            builder.AddAzureOpenAIChatCompletion(
                deploymentName: _options.DeploymentName,
                endpoint: _options.Endpoint,
                apiKey: _options.ApiKey);
        }

        return builder.Build();
    }
}
