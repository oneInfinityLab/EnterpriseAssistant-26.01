namespace EnterpriseAssistant.Infrastructure.Data;

using System;
using EnterpriseAssistant.Core.Models;
using Microsoft.EntityFrameworkCore;

/// <summary>
/// Entity Framework Core database context for persistent Enterprise Assistant workflows and activity logs.
/// Defaults to SQLite locally and can be swapped to Azure SQL or PostgreSQL via configuration.
/// </summary>
public sealed class EnterpriseAssistantDbContext : DbContext
{
    public EnterpriseAssistantDbContext(DbContextOptions<EnterpriseAssistantDbContext> options)
        : base(options)
    {
    }

    public DbSet<IssueResponse> Issues => Set<IssueResponse>();
    public DbSet<PocResponse> Pocs => Set<PocResponse>();
    public DbSet<WeekendExclusionResponse> WeekendExclusions => Set<WeekendExclusionResponse>();
    public DbSet<AzureVmActionResponse> AzureVmActions => Set<AzureVmActionResponse>();
    public DbSet<AribaRequisitionResponse> AribaRequisitions => Set<AribaRequisitionResponse>();
    public DbSet<ActivityLogEntity> ActivityLogs => Set<ActivityLogEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<IssueResponse>(e =>
        {
            e.HasKey(x => x.Id);
            e.HasIndex(x => x.CreatedById);
            e.HasIndex(x => x.CreatedDate);
        });

        modelBuilder.Entity<PocResponse>(e =>
        {
            e.HasKey(x => x.Id);
            e.HasIndex(x => x.RequestedById);
            e.HasIndex(x => x.RequestedDate);
        });

        modelBuilder.Entity<WeekendExclusionResponse>(e =>
        {
            e.HasKey(x => x.Id);
            e.HasIndex(x => x.RequestedById);
            e.HasIndex(x => x.RequestedDate);
        });

        modelBuilder.Entity<AzureVmActionResponse>(e =>
        {
            e.HasKey(x => x.Id);
            e.HasIndex(x => x.RequestedById);
            e.HasIndex(x => x.RequestedDate);
        });

        modelBuilder.Entity<AribaRequisitionResponse>(e =>
        {
            e.HasKey(x => x.Id);
            e.HasIndex(x => x.RequestedById);
            e.HasIndex(x => x.RequestedDate);
        });

        modelBuilder.Entity<ActivityLogEntity>(e =>
        {
            e.HasKey(x => x.Id);
            e.HasIndex(x => x.Timestamp);
        });
    }
}

public sealed class ActivityLogEntity
{
    public long Id { get; set; }
    public DateTime Timestamp { get; set; }
    public string Message { get; set; } = string.Empty;
}
