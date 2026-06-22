namespace Shared.SeedData.Models;

/// <summary>An employee (worker) at the firm.</summary>
public sealed class SeedPerson
{
    public required string Id { get; init; }
    public required string FirstName { get; init; }
    public required string LastName { get; init; }
    public required string Email { get; init; }
    public required string Title { get; init; }

    /// <summary>1 = most senior (Partner). Lower rank number = more senior.</summary>
    public required int TitleRank { get; init; }
    public required string PracticeGroupId { get; init; }
    public string? ManagerId { get; init; }
    public required decimal HourlyBillRate { get; init; }
    public required decimal AnnualSalary { get; init; }
    public required string Phone { get; init; }

    public string FullName => $"{FirstName} {LastName}";

    /// <summary>Partner-level employees (rank 1) may be responsible partners on matters.</summary>
    public bool IsPartner => TitleRank == 1;
}
