namespace EnterpriseAssistant.Infrastructure.Configuration;

/// <summary>
/// Configuration options for selecting the Entity Framework Core database provider.
/// </summary>
public sealed class PersistenceOptions
{
    public string Provider { get; init; } = "Sqlite";
}
