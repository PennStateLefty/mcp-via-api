namespace Shared.SeedData.Models;

public enum MatterStatus
{
    Active,
    OnHold,
    Closed
}

/// <summary>A matter (legal) or engagement (advisory) performed for a client.</summary>
public sealed class SeedMatter
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    public required string ClientId { get; init; }
    public required string ResponsiblePartnerPersonId { get; init; }
    public required string PracticeGroupId { get; init; }
    public required MatterStatus Status { get; init; }
    public required decimal BudgetHours { get; init; }
    public required DateOnly OpenedDate { get; init; }
}
