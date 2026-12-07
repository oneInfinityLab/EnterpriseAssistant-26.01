namespace EnterpriseAssistant.Infrastructure.Data;

using System;
using System.Collections.Generic;
using System.Linq;
using EnterpriseAssistant.Core.Interfaces;
using EnterpriseAssistant.Core.Models;
using EnterpriseAssistant.Core.Models.Dashboard;
using Microsoft.EntityFrameworkCore;

public sealed class EfIssueRepository : IIssueRepository
{
    private readonly IDbContextFactory<EnterpriseAssistantDbContext> _factory;

    public EfIssueRepository(IDbContextFactory<EnterpriseAssistantDbContext> factory) => _factory = factory;

    public IssueResponse CreateIssue(IssueRequest request, string createdById, string createdByName)
    {
        var issue = new IssueResponse
        {
            Id = Guid.NewGuid().ToString(),
            Title = request.Title.Trim(),
            Description = request.Description.Trim(),
            Priority = string.IsNullOrWhiteSpace(request.Priority) ? "Medium" : request.Priority.Trim(),
            Status = "Open",
            CreatedById = createdById,
            CreatedBy = string.IsNullOrWhiteSpace(createdByName) ? createdById : createdByName,
            CreatedDate = DateTime.UtcNow
        };

        using var db = _factory.CreateDbContext();
        db.Issues.Add(issue);
        db.SaveChanges();
        return issue;
    }

    public IssueResponse? GetIssueById(string id)
    {
        using var db = _factory.CreateDbContext();
        return db.Issues.AsNoTracking().FirstOrDefault(i => i.Id == id);
    }

    public IReadOnlyList<IssueResponse> GetIssuesByCreatorId(string createdById)
    {
        using var db = _factory.CreateDbContext();
        return db.Issues.AsNoTracking()
            .Where(i => i.CreatedById == createdById)
            .OrderByDescending(i => i.CreatedDate)
            .ToList();
    }

    public int GetIssueCount()
    {
        using var db = _factory.CreateDbContext();
        return db.Issues.Count();
    }

    public IReadOnlyList<IssueResponse> GetAll()
    {
        using var db = _factory.CreateDbContext();
        return db.Issues.AsNoTracking().ToList();
    }
}

public sealed class EfPocRepository : IPocRepository
{
    private readonly IDbContextFactory<EnterpriseAssistantDbContext> _factory;

    public EfPocRepository(IDbContextFactory<EnterpriseAssistantDbContext> factory) => _factory = factory;

    public PocResponse CreatePoc(PocRequest request, string requestedById, string requestedByName)
    {
        var poc = new PocResponse
        {
            Id = Guid.NewGuid().ToString(),
            Title = request.Title.Trim(),
            Customer = request.Customer.Trim(),
            BusinessJustification = request.BusinessJustification.Trim(),
            Status = "Submitted",
            RequestedById = requestedById,
            RequestedBy = string.IsNullOrWhiteSpace(requestedByName) ? requestedById : requestedByName,
            RequestedDate = DateTime.UtcNow
        };

        using var db = _factory.CreateDbContext();
        db.Pocs.Add(poc);
        db.SaveChanges();
        return poc;
    }

    public PocResponse? GetPocById(string id)
    {
        using var db = _factory.CreateDbContext();
        return db.Pocs.AsNoTracking().FirstOrDefault(p => p.Id == id);
    }

    public IReadOnlyList<PocResponse> GetPocsByRequesterId(string requestedById)
    {
        using var db = _factory.CreateDbContext();
        return db.Pocs.AsNoTracking()
            .Where(p => p.RequestedById == requestedById)
            .OrderByDescending(p => p.RequestedDate)
            .ToList();
    }

    public int GetPocCount()
    {
        using var db = _factory.CreateDbContext();
        return db.Pocs.Count();
    }

    public IReadOnlyList<PocResponse> GetAll()
    {
        using var db = _factory.CreateDbContext();
        return db.Pocs.AsNoTracking().ToList();
    }
}

public sealed class EfWeekendExclusionRepository : IWeekendExclusionRepository
{
    private readonly IDbContextFactory<EnterpriseAssistantDbContext> _factory;

    public EfWeekendExclusionRepository(IDbContextFactory<EnterpriseAssistantDbContext> factory) => _factory = factory;

    public WeekendExclusionResponse CreateWeekendExclusion(
        WeekendExclusionRequest request,
        string requestedById,
        string requestedByName)
    {
        var exclusion = new WeekendExclusionResponse
        {
            Id = Guid.NewGuid().ToString(),
            ApplicationName = request.ApplicationName.Trim(),
            ChangeRequest = request.ChangeRequest.Trim(),
            WeekendDate = request.WeekendDate.Trim(),
            Justification = request.Justification.Trim(),
            Status = "Pending",
            RequestedById = requestedById,
            RequestedBy = string.IsNullOrWhiteSpace(requestedByName) ? requestedById : requestedByName,
            RequestedDate = DateTime.UtcNow
        };

        using var db = _factory.CreateDbContext();
        db.WeekendExclusions.Add(exclusion);
        db.SaveChanges();
        return exclusion;
    }

    public IReadOnlyList<WeekendExclusionResponse> GetWeekendExclusions()
    {
        using var db = _factory.CreateDbContext();
        return db.WeekendExclusions.AsNoTracking().ToList();
    }

    public IReadOnlyList<WeekendExclusionResponse> GetWeekendExclusionsByRequesterId(string requestedById)
    {
        using var db = _factory.CreateDbContext();
        return db.WeekendExclusions.AsNoTracking()
            .Where(e => e.RequestedById == requestedById)
            .OrderByDescending(e => e.RequestedDate)
            .ToList();
    }

    public int GetWeekendExclusionCount()
    {
        using var db = _factory.CreateDbContext();
        return db.WeekendExclusions.Count();
    }

    public IReadOnlyList<WeekendExclusionResponse> GetAll()
    {
        using var db = _factory.CreateDbContext();
        return db.WeekendExclusions.AsNoTracking().ToList();
    }
}

public sealed class EfAzureVmRepository : IAzureVmRepository
{
    private readonly IDbContextFactory<EnterpriseAssistantDbContext> _factory;

    public EfAzureVmRepository(IDbContextFactory<EnterpriseAssistantDbContext> factory) => _factory = factory;

    public AzureVmActionResponse CreateAction(
        AzureVmActionRequest request,
        string requestedById,
        string requestedByName,
        string? statusOverride = null)
    {
        var status = !string.IsNullOrWhiteSpace(statusOverride)
            ? statusOverride
            : request.Action switch
            {
                "Status" => "Running (Simulated)",
                "Start" => "Start Queued",
                "Stop" => "Stop Queued",
                "Restart" => "Restart Queued",
                _ => "Queued"
            };

        var action = new AzureVmActionResponse
        {
            Id = Guid.NewGuid().ToString(),
            VmName = request.VmName.Trim(),
            ResourceGroup = request.ResourceGroup.Trim(),
            Action = request.Action.Trim(),
            Status = status,
            Justification = request.Justification.Trim(),
            RequestedById = requestedById,
            RequestedBy = string.IsNullOrWhiteSpace(requestedByName) ? requestedById : requestedByName,
            RequestedDate = DateTime.UtcNow
        };

        using var db = _factory.CreateDbContext();
        db.AzureVmActions.Add(action);
        db.SaveChanges();
        return action;
    }

    public AzureVmActionResponse? GetActionByIdForRequester(string id, string requestedById)
    {
        using var db = _factory.CreateDbContext();
        return db.AzureVmActions.AsNoTracking()
            .FirstOrDefault(a => a.Id == id && a.RequestedById == requestedById);
    }

    public AzureVmActionResponse? UpdateActionStatus(string id, string requestedById, string newStatus)
    {
        using var db = _factory.CreateDbContext();
        var updated = db.AzureVmActions
            .Where(a => a.Id == id && a.RequestedById == requestedById)
            .ExecuteUpdate(s => s.SetProperty(a => a.Status, newStatus));

        if (updated == 0)
        {
            return null;
        }

        return db.AzureVmActions.AsNoTracking()
            .FirstOrDefault(a => a.Id == id && a.RequestedById == requestedById);
    }

    public IReadOnlyList<AzureVmActionResponse> GetActionsByRequesterId(string requestedById)
    {
        using var db = _factory.CreateDbContext();
        return db.AzureVmActions.AsNoTracking()
            .Where(a => a.RequestedById == requestedById)
            .OrderByDescending(a => a.RequestedDate)
            .ToList();
    }

    public int GetActionCount()
    {
        using var db = _factory.CreateDbContext();
        return db.AzureVmActions.Count();
    }

    public IReadOnlyList<AzureVmActionResponse> GetAll()
    {
        using var db = _factory.CreateDbContext();
        return db.AzureVmActions.AsNoTracking().ToList();
    }
}

public sealed class EfActivityFeedService : IActivityFeedService
{
    private readonly IDbContextFactory<EnterpriseAssistantDbContext> _factory;

    public EfActivityFeedService(IDbContextFactory<EnterpriseAssistantDbContext> factory) => _factory = factory;

    public void AddActivity(string message)
    {
        if (string.IsNullOrWhiteSpace(message)) return;

        using var db = _factory.CreateDbContext();
        db.ActivityLogs.Add(new ActivityLogEntity
        {
            Timestamp = DateTime.UtcNow,
            Message = message.Trim()
        });
        db.SaveChanges();
    }

    public IReadOnlyList<ActivityFeedItemDto> GetActivities()
    {
        using var db = _factory.CreateDbContext();
        return db.ActivityLogs.AsNoTracking()
            .OrderByDescending(a => a.Timestamp)
            .Take(20)
            .Select(a => new ActivityFeedItemDto
            {
                Timestamp = a.Timestamp,
                Message = a.Message
            })
            .ToList();
    }
}

public sealed class InMemoryAzureVmRepository : IAzureVmRepository
{
    private readonly object _lock = new();
    private readonly List<AzureVmActionResponse> _actions = new();

    public AzureVmActionResponse CreateAction(
        AzureVmActionRequest request,
        string requestedById,
        string requestedByName,
        string? statusOverride = null)
    {
        var status = !string.IsNullOrWhiteSpace(statusOverride)
            ? statusOverride
            : request.Action switch
            {
                "Status" => "Running (Simulated)",
                "Start" => "Start Queued",
                "Stop" => "Stop Queued",
                "Restart" => "Restart Queued",
                _ => "Queued"
            };

        var action = new AzureVmActionResponse
        {
            Id = Guid.NewGuid().ToString(),
            VmName = request.VmName.Trim(),
            ResourceGroup = request.ResourceGroup.Trim(),
            Action = request.Action.Trim(),
            Status = status,
            Justification = request.Justification.Trim(),
            RequestedById = requestedById,
            RequestedBy = string.IsNullOrWhiteSpace(requestedByName) ? requestedById : requestedByName,
            RequestedDate = DateTime.UtcNow
        };

        lock (_lock)
        {
            _actions.Add(action);
        }

        return action;
    }

    public AzureVmActionResponse? GetActionByIdForRequester(string id, string requestedById)
    {
        lock (_lock)
        {
            return _actions.FirstOrDefault(a =>
                a.Id.Equals(id, StringComparison.OrdinalIgnoreCase) &&
                a.RequestedById.Equals(requestedById, StringComparison.OrdinalIgnoreCase));
        }
    }

    public AzureVmActionResponse? UpdateActionStatus(string id, string requestedById, string newStatus)
    {
        lock (_lock)
        {
            var index = _actions.FindIndex(a =>
                a.Id.Equals(id, StringComparison.OrdinalIgnoreCase) &&
                a.RequestedById.Equals(requestedById, StringComparison.OrdinalIgnoreCase));
            if (index < 0)
            {
                return null;
            }

            var current = _actions[index];
            var updated = new AzureVmActionResponse
            {
                Id = current.Id,
                VmName = current.VmName,
                ResourceGroup = current.ResourceGroup,
                Action = current.Action,
                Status = newStatus,
                Justification = current.Justification,
                RequestedById = current.RequestedById,
                RequestedBy = current.RequestedBy,
                RequestedDate = current.RequestedDate
            };
            _actions[index] = updated;
            return updated;
        }
    }

    public IReadOnlyList<AzureVmActionResponse> GetActionsByRequesterId(string requestedById)
    {
        lock (_lock)
        {
            return _actions
                .Where(a => a.RequestedById.Equals(requestedById, StringComparison.OrdinalIgnoreCase))
                .OrderByDescending(a => a.RequestedDate)
                .ToList();
        }
    }

    public int GetActionCount()
    {
        lock (_lock)
        {
            return _actions.Count;
        }
    }

    public IReadOnlyList<AzureVmActionResponse> GetAll()
    {
        lock (_lock)
        {
            return _actions.ToList();
        }
    }
}

public sealed class EfAribaRepository : IAribaRepository
{
    private const decimal ManagerApprovalThreshold = 5000m;
    private readonly IDbContextFactory<EnterpriseAssistantDbContext> _factory;

    public EfAribaRepository(IDbContextFactory<EnterpriseAssistantDbContext> factory) => _factory = factory;

    public AribaRequisitionResponse CreateRequisition(
        AribaRequisitionRequest request,
        string requestedById,
        string requestedByName)
    {
        var req = new AribaRequisitionResponse
        {
            Id = Guid.NewGuid().ToString(),
            ItemDescription = request.ItemDescription.Trim(),
            Vendor = request.Vendor.Trim(),
            EstimatedCost = request.EstimatedCost,
            CostCenter = request.CostCenter.Trim(),
            Justification = request.Justification.Trim(),
            Status = request.EstimatedCost >= ManagerApprovalThreshold ? "PendingApproval" : "AutoApproved",
            RequestedById = requestedById,
            RequestedBy = string.IsNullOrWhiteSpace(requestedByName) ? requestedById : requestedByName,
            RequestedDate = DateTime.UtcNow
        };

        using var db = _factory.CreateDbContext();
        db.AribaRequisitions.Add(req);
        db.SaveChanges();
        return req;
    }

    public AribaRequisitionResponse? ApproveRequisition(string id)
    {
        using var db = _factory.CreateDbContext();
        var entity = db.AribaRequisitions.FirstOrDefault(r => r.Id == id);
        if (entity is null) return null;
        entity.Status = "Approved";
        db.SaveChanges();
        return entity;
    }

    public IReadOnlyList<AribaRequisitionResponse> GetRequisitionsByRequesterId(string requestedById)
    {
        using var db = _factory.CreateDbContext();
        return db.AribaRequisitions.AsNoTracking()
            .Where(r => r.RequestedById == requestedById)
            .OrderByDescending(r => r.RequestedDate)
            .ToList();
    }

    public int GetRequisitionCount()
    {
        using var db = _factory.CreateDbContext();
        return db.AribaRequisitions.Count();
    }

    public IReadOnlyList<AribaRequisitionResponse> GetAll()
    {
        using var db = _factory.CreateDbContext();
        return db.AribaRequisitions.AsNoTracking().ToList();
    }
}

public sealed class InMemoryAribaRepository : IAribaRepository
{
    private const decimal ManagerApprovalThreshold = 5000m;
    private readonly object _lock = new();
    private readonly List<AribaRequisitionResponse> _items = new();

    public AribaRequisitionResponse CreateRequisition(
        AribaRequisitionRequest request,
        string requestedById,
        string requestedByName)
    {
        var req = new AribaRequisitionResponse
        {
            Id = Guid.NewGuid().ToString(),
            ItemDescription = request.ItemDescription.Trim(),
            Vendor = request.Vendor.Trim(),
            EstimatedCost = request.EstimatedCost,
            CostCenter = request.CostCenter.Trim(),
            Justification = request.Justification.Trim(),
            Status = request.EstimatedCost >= ManagerApprovalThreshold ? "PendingApproval" : "AutoApproved",
            RequestedById = requestedById,
            RequestedBy = string.IsNullOrWhiteSpace(requestedByName) ? requestedById : requestedByName,
            RequestedDate = DateTime.UtcNow
        };

        lock (_lock)
        {
            _items.Add(req);
        }

        return req;
    }

    public AribaRequisitionResponse? ApproveRequisition(string id)
    {
        lock (_lock)
        {
            var item = _items.FirstOrDefault(r => r.Id.Equals(id, StringComparison.OrdinalIgnoreCase));
            if (item is null) return null;
            item.Status = "Approved";
            return item;
        }
    }

    public IReadOnlyList<AribaRequisitionResponse> GetRequisitionsByRequesterId(string requestedById)
    {
        lock (_lock)
        {
            return _items
                .Where(r => r.RequestedById.Equals(requestedById, StringComparison.OrdinalIgnoreCase))
                .OrderByDescending(r => r.RequestedDate)
                .ToList();
        }
    }

    public int GetRequisitionCount()
    {
        lock (_lock)
        {
            return _items.Count;
        }
    }

    public IReadOnlyList<AribaRequisitionResponse> GetAll()
    {
        lock (_lock)
        {
            return _items.ToList();
        }
    }
}
