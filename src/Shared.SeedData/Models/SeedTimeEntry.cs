namespace Shared.SeedData.Models;

/// <summary>A single timesheet entry: time a person billed to a matter.</summary>
public sealed class SeedTimeEntry
{
    public required string Id { get; init; }
    public required string PersonId { get; init; }
    public required string MatterId { get; init; }
    public required DateOnly Date { get; init; }
    public required decimal Hours { get; init; }
    public required decimal BillRate { get; init; }
    public required string Narrative { get; init; }

    /// <summary>Billable amount for this entry (Hours x BillRate).</summary>
    public decimal Amount => Math.Round(Hours * BillRate, 2);
}
