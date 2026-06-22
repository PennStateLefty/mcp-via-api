namespace MockWorkdayApi.Models;

public class Person
{
    public required string Id { get; set; }
    public required string FirstName { get; set; }
    public required string LastName { get; set; }
    public required string Email { get; set; }
    public required string JobTitle { get; set; }
    public decimal Salary { get; set; }
    public required string Phone { get; set; }

    /// <summary>Hourly rate billed to clients for this person's time.</summary>
    public decimal HourlyBillRate { get; set; }

    /// <summary>Id of the practice group / department this person belongs to.</summary>
    public required string PracticeGroupId { get; set; }

    /// <summary>Id of this person's manager, or null for group leadership.</summary>
    public string? ManagerId { get; set; }
}
