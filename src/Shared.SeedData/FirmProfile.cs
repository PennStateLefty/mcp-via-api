namespace Shared.SeedData;

/// <summary>A title level within a firm, ordered by seniority (rank 1 = most senior).</summary>
public sealed record TitleLevel(int Rank, string Name, decimal MinBillRate, decimal MaxBillRate, decimal AnnualSalary);

/// <summary>
/// Static configuration describing how a given firm flavor is shaped:
/// terminology, departments, titles/levels, client industries, and matter naming.
/// </summary>
public sealed class FirmProfile
{
    public required FirmType FirmType { get; init; }
    public required string DisplayName { get; init; }
    public required string EngagementNoun { get; init; }
    public required string EmailDomain { get; init; }
    public required IReadOnlyList<string> GroupNames { get; init; }

    /// <summary>Per-group head count for each title rank (index aligns with <see cref="Titles"/>).</summary>
    public required IReadOnlyList<int> GroupComposition { get; init; }
    public required IReadOnlyList<TitleLevel> Titles { get; init; }
    public required IReadOnlyList<string> MatterPrefixes { get; init; }
    public required IReadOnlyList<string> Narratives { get; init; }

    public static FirmProfile For(FirmType firmType) => firmType switch
    {
        FirmType.Legal => Legal,
        FirmType.Advisory => Advisory,
        _ => throw new ArgumentOutOfRangeException(nameof(firmType), firmType, "Unknown firm type")
    };

    public static FirmType Parse(string? value) =>
        value?.Trim().ToLowerInvariant() switch
        {
            "advisory" or "tax" or "audit" => FirmType.Advisory,
            "legal" or "law" or null or "" => FirmType.Legal,
            _ => FirmType.Legal
        };

    private static readonly FirmProfile Legal = new()
    {
        FirmType = FirmType.Legal,
        DisplayName = "Brightwater Legal LLP",
        EngagementNoun = "Matter",
        EmailDomain = "brightwaterlegal.com",
        GroupNames = ["Litigation", "Corporate / M&A", "Intellectual Property", "Real Estate", "Employment"],
        GroupComposition = [2, 1, 2, 3, 2],
        Titles =
        [
            new(1, "Partner", 750m, 1100m, 420000m),
            new(2, "Counsel", 550m, 700m, 280000m),
            new(3, "Senior Associate", 450m, 600m, 210000m),
            new(4, "Associate", 300m, 450m, 165000m),
            new(5, "Paralegal", 175m, 275m, 95000m)
        ],
        MatterPrefixes =
        [
            "Acquisition of", "Defense of", "Licensing for", "Lease Negotiation for",
            "Employment Dispute -", "Patent Filing for", "Merger Review for", "Compliance Review -"
        ],
        Narratives =
        [
            "Review and revise draft agreement",
            "Prepare for and attend client conference",
            "Legal research on governing precedent",
            "Draft motion and supporting brief",
            "Correspondence with opposing counsel",
            "Due diligence document review",
            "Prepare closing checklist and deliverables"
        ]
    };

    private static readonly FirmProfile Advisory = new()
    {
        FirmType = FirmType.Advisory,
        DisplayName = "Sterling Tax & Advisory LLP",
        EngagementNoun = "Engagement",
        EmailDomain = "sterlingadvisory.com",
        GroupNames = ["Audit", "Tax", "Advisory", "Risk Consulting", "Transaction Services"],
        GroupComposition = [2, 1, 2, 2, 2, 2],
        Titles =
        [
            new(1, "Partner", 650m, 950m, 400000m),
            new(2, "Director", 500m, 700m, 260000m),
            new(3, "Senior Manager", 400m, 550m, 195000m),
            new(4, "Manager", 300m, 450m, 150000m),
            new(5, "Senior Associate", 225m, 325m, 110000m),
            new(6, "Associate", 150m, 250m, 80000m)
        ],
        MatterPrefixes =
        [
            "Annual Audit of", "Tax Provision for", "Transfer Pricing Review -", "Risk Assessment for",
            "Due Diligence for", "Internal Controls Review -", "M&A Advisory for", "Year-End Close for"
        ],
        Narratives =
        [
            "Test of internal controls",
            "Substantive testing of account balances",
            "Prepare tax workpapers and reconciliations",
            "Client planning meeting and walkthrough",
            "Review of supporting documentation",
            "Draft findings and recommendations memo",
            "Prepare deliverable for partner review"
        ]
    };
}
