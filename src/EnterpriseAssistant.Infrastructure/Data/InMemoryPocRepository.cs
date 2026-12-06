namespace EnterpriseAssistant.Infrastructure.Data;

using EnterpriseAssistant.Core.Interfaces;
using EnterpriseAssistant.Core.Models;
using System;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// Thread-safe in-memory storage for proof of concept requests.
/// </summary>
public sealed class InMemoryPocRepository : IPocRepository
{
    private readonly object _lock = new();
    private readonly List<PocResponse> _pocs = new();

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

        lock (_lock)
        {
            _pocs.Add(poc);
        }

        return poc;
    }

    public PocResponse? GetPocById(string id)
    {
        lock (_lock)
        {
            return _pocs.FirstOrDefault(p => p.Id.Equals(id, StringComparison.OrdinalIgnoreCase));
        }
    }

    public IReadOnlyList<PocResponse> GetPocsByRequesterId(string requestedById)
    {
        lock (_lock)
        {
            return _pocs
                .Where(p => p.RequestedById.Equals(requestedById, StringComparison.OrdinalIgnoreCase))
                .OrderByDescending(p => p.RequestedDate)
                .ToList();
        }
    }

    public int GetPocCount()
    {
        lock (_lock)
        {
            return _pocs.Count;
        }
    }

    public IReadOnlyList<PocResponse> GetAll()
    {
        lock (_lock)
        {
            return _pocs.ToList();
        }
    }
}
