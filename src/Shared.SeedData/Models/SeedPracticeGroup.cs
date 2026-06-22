namespace Shared.SeedData.Models;

/// <summary>A department / practice group (legal) or service line (advisory).</summary>
public sealed class SeedPracticeGroup
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    public required string ManagerPersonId { get; init; }
    public required string CostCenterCode { get; init; }
    public required List<string> MemberPersonIds { get; init; }
}
