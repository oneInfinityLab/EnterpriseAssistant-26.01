namespace EnterpriseAssistant.Infrastructure.Data;

using System;
using EnterpriseAssistant.Core.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

/// <summary>
/// Configures Entity Framework Core database providers (Sqlite default, SqlServer, Npgsql/Postgres, or InMemory).
/// </summary>
public static class DatabaseProviderExtensions
{
    public const string DefaultSqliteConnection = "Data Source=enterprise-assistant.db";

    public static string ResolveProvider(IConfiguration configuration)
    {
        var raw = configuration["Persistence:Provider"];
        return string.IsNullOrWhiteSpace(raw) ? "Sqlite" : raw.Trim();
    }

    public static void ConfigureEnterpriseDatabaseOptions(
        DbContextOptionsBuilder options,
        string provider,
        string? connectionString)
    {
        ArgumentNullException.ThrowIfNull(options);

        var normalized = string.IsNullOrWhiteSpace(provider) ? "Sqlite" : provider.Trim();

        if (normalized.Equals("Sqlite", StringComparison.OrdinalIgnoreCase))
        {
            var effectiveConnection = string.IsNullOrWhiteSpace(connectionString)
                ? DefaultSqliteConnection
                : connectionString;
            options.UseSqlite(effectiveConnection);
            return;
        }

        if (normalized.Equals("SqlServer", StringComparison.OrdinalIgnoreCase))
        {
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new InvalidOperationException(
                    "ConnectionStrings:DefaultConnection is required when Persistence:Provider is SqlServer.");
            }

            options.UseSqlServer(connectionString, sql => sql.EnableRetryOnFailure());
            return;
        }

        if (normalized.Equals("Npgsql", StringComparison.OrdinalIgnoreCase) ||
            normalized.Equals("Postgres", StringComparison.OrdinalIgnoreCase) ||
            normalized.Equals("PostgreSQL", StringComparison.OrdinalIgnoreCase))
        {
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new InvalidOperationException(
                    "ConnectionStrings:DefaultConnection is required when Persistence:Provider is Npgsql/Postgres.");
            }

            options.UseNpgsql(connectionString, pg => pg.EnableRetryOnFailure());
            return;
        }

        throw new InvalidOperationException(
            $"Unsupported Persistence:Provider '{provider}'. Supported values: Sqlite, SqlServer, Npgsql, Postgres, InMemory.");
    }

    public static string AddEnterprisePersistence(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var provider = ResolveProvider(configuration);
        if (provider.Equals("InMemory", StringComparison.OrdinalIgnoreCase))
        {
            services.AddSingleton<IIssueRepository, InMemoryIssueRepository>();
            services.AddSingleton<IPocRepository, InMemoryPocRepository>();
            services.AddSingleton<IWeekendExclusionRepository, InMemoryWeekendExclusionRepository>();
            services.AddSingleton<IAzureVmRepository, InMemoryAzureVmRepository>();
            services.AddSingleton<IAribaRepository, InMemoryAribaRepository>();
            return provider;
        }

        var connectionString = configuration.GetConnectionString("DefaultConnection");

        services.AddDbContextFactory<EnterpriseAssistantDbContext>(options =>
            ConfigureEnterpriseDatabaseOptions(options, provider, connectionString));

        services.AddSingleton<IIssueRepository, EfIssueRepository>();
        services.AddSingleton<IPocRepository, EfPocRepository>();
        services.AddSingleton<IWeekendExclusionRepository, EfWeekendExclusionRepository>();
        services.AddSingleton<IAzureVmRepository, EfAzureVmRepository>();
        services.AddSingleton<IAribaRepository, EfAribaRepository>();
        services.AddSingleton<IActivityFeedService, EfActivityFeedService>();
        return provider;
    }

    public static void InitializeEnterpriseDatabase(
        this IServiceProvider services,
        string provider)
    {
        if (provider.Equals("InMemory", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        var dbFactory = services.GetRequiredService<IDbContextFactory<EnterpriseAssistantDbContext>>();
        using var db = dbFactory.CreateDbContext();

        if (provider.Equals("Sqlite", StringComparison.OrdinalIgnoreCase))
        {
            db.Database.Migrate();
        }
        else
        {
            db.Database.EnsureCreated();
        }
    }
}
