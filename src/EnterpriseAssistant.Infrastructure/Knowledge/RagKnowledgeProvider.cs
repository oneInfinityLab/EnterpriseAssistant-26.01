namespace EnterpriseAssistant.Infrastructure.Knowledge;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using EnterpriseAssistant.Core.Interfaces;
using EnterpriseAssistant.Core.Models;

/// <summary>
/// Token-weighted TF-IDF style Retrieval-Augmented Generation (RAG) knowledge provider.
/// Ranks enterprise runbooks and policies by lexical relevance and returns top-K cited snippets.
/// Designed behind IKnowledgeProvider for seamless swap to Azure AI Search / SharePoint.
/// </summary>
public sealed class RagKnowledgeProvider : IKnowledgeProvider
{
    private static readonly IReadOnlyList<KnowledgeDocument> Corpus =
    [
        new KnowledgeDocument
        {
            Id = "kb-issue-001",
            Title = "Enterprise Issue Management & SLA Runbook",
            Category = "Operations",
            Content = "Log production incidents via Raise Issue or chat ('create issue <title>'). Critical issues have a 15-minute response SLA; High priority has a 1-hour SLA; Medium defaults to 4 hours."
        },
        new KnowledgeDocument
        {
            Id = "kb-poc-002",
            Title = "Proof of Concept (POC) Governance Guidelines",
            Category = "Presales",
            Content = "All customer POC requests require a target customer name, business justification, and clear success criteria. Approved POC sandboxes are provisioned for 30 days."
        },
        new KnowledgeDocument
        {
            Id = "kb-weekend-003",
            Title = "Weekend Change Freeze & Exclusion Policy",
            Category = "Change Management",
            Content = "Production deployments are frozen Friday 18:00 UTC to Monday 06:00 UTC. Submit a Weekend Exclusion with a valid Change Request number before Friday 14:00 UTC to avoid deployment blocks."
        },
        new KnowledgeDocument
        {
            Id = "kb-azurevm-004",
            Title = "Azure Virtual Machine RBAC & Lifecycle Runbook",
            Category = "Cloud Operations",
            Content = "Read-only Status checks are permitted for all operations engineers. Start, Stop, and Restart actions on production Azure VMs require operational justification and are logged in the audit trail."
        },
        new KnowledgeDocument
        {
            Id = "kb-ariba-005",
            Title = "SAP Ariba Procurement & Approval Threshold Policy",
            Category = "Procurement",
            Content = "Purchase requisitions under $5,000 USD against valid IT cost centers (e.g., CC-4100-IT) are AutoApproved. Requisitions of $5,000 USD or above enter PendingApproval and require cost-center manager sign-off before PO issuance."
        },
        new KnowledgeDocument
        {
            Id = "kb-vpn-006",
            Title = "Global VPN & Entra ID Troubleshooting Guide",
            Category = "Security",
            Content = "If VPN authentication times out for EMEA or APAC users, verify Microsoft Entra ID MFA token freshness, clear stale Split-Tunnel cache, and raise a High-priority issue if failures persist across regions."
        }
    ];

    public Task<KnowledgeSearchResult> SearchAsync(string query)
    {
        if (string.IsNullOrWhiteSpace(query))
        {
            return Task.FromResult(new KnowledgeSearchResult
            {
                Query = string.Empty,
                Results = Corpus.Take(3).ToList()
            });
        }

        var queryTokens = Tokenize(query);
        if (queryTokens.Count == 0)
        {
            return Task.FromResult(new KnowledgeSearchResult
            {
                Query = query,
                Results = []
            });
        }

        var totalDocs = Corpus.Count;
        var docTokenSets = Corpus.Select(doc => (
            Doc: doc,
            Tokens: Tokenize($"{doc.Title} {doc.Category} {doc.Content}")
        )).ToList();

        var scored = new List<(KnowledgeDocument Doc, double Score)>();

        foreach (var (doc, docTokens) in docTokenSets)
        {
            double score = 0;
            foreach (var qToken in queryTokens)
            {
                var df = docTokenSets.Count(d => d.Tokens.Any(t => t.Contains(qToken, StringComparison.OrdinalIgnoreCase)));
                if (df == 0) continue;

                var tf = docTokens.Count(t => t.Contains(qToken, StringComparison.OrdinalIgnoreCase));
                if (tf == 0) continue;

                var idf = Math.Log((double)(totalDocs + 1) / (df + 1)) + 1.0;
                var titleBoost = doc.Title.Contains(qToken, StringComparison.OrdinalIgnoreCase) ? 1.5 : 1.0;
                score += tf * idf * titleBoost;
            }

            if (score > 0)
            {
                scored.Add((doc, Math.Round(score, 2)));
            }
        }

        var topResults = scored
            .OrderByDescending(x => x.Score)
            .Take(3)
            .Select(x => new KnowledgeDocument
            {
                Id = x.Doc.Id,
                Title = $"{x.Doc.Title} [RAG Score: {x.Score:0.00}]",
                Category = x.Doc.Category,
                Content = x.Doc.Content
            })
            .ToList();

        return Task.FromResult(new KnowledgeSearchResult
        {
            Query = query,
            Results = topResults
        });
    }

    private static List<string> Tokenize(string text)
    {
        return text
            .ToLowerInvariant()
            .Split([' ', ',', '.', ';', ':', '?', '!', '-', '/', '(', ')', '\'', '"', '\n', '\r'], StringSplitOptions.RemoveEmptyEntries)
            .Where(t => t.Length >= 2)
            .Distinct()
            .ToList();
    }
}
