namespace Shared.SeedData.Models;

/// <summary>
/// A fully-populated, relationally-consistent dataset for one firm flavor.
/// All cross-references (manager, practice group, client, matter, person) are
/// guaranteed to resolve within this dataset by construction.
/// </summary>
public sealed class SeedDataSet
{
    public required FirmType FirmType { get; init; }
    public required string FirmDisplayName { get; init; }

    /// <summary>"Matter" for legal, "Engagement" for advisory.</summary>
    public required string EngagementNoun { get; init; }

    public required IReadOnlyList<SeedPerson> People { get; init; }
    public required IReadOnlyList<SeedPracticeGroup> PracticeGroups { get; init; }
    public required IReadOnlyList<SeedClient> Clients { get; init; }
    public required IReadOnlyList<SeedMatter> Matters { get; init; }
    public required IReadOnlyList<SeedTimeEntry> TimeEntries { get; init; }
    public required IReadOnlyList<SeedInvoice> Invoices { get; init; }
}
