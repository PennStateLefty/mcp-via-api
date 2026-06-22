namespace Shared.SeedData.Models;

/// <summary>A client (customer) of the firm.</summary>
public sealed class SeedClient
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    public required string Industry { get; init; }
    public required string PrimaryContactName { get; init; }
    public required string PrimaryContactEmail { get; init; }
}
