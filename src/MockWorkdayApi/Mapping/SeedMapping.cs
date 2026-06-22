using Shared.SeedData.Models;
using MockWorkdayApi.Models;

namespace MockWorkdayApi.Mapping;

/// <summary>Maps shared seed entities to the Workday API contract models.</summary>
public static class SeedMapping
{
    public static Person ToPerson(this SeedPerson p) => new()
    {
        Id = p.Id,
        FirstName = p.FirstName,
        LastName = p.LastName,
        Email = p.Email,
        JobTitle = p.Title,
        Salary = p.AnnualSalary,
        Phone = p.Phone,
        HourlyBillRate = p.HourlyBillRate,
        PracticeGroupId = p.PracticeGroupId,
        ManagerId = p.ManagerId
    };

    public static ManagingUnit ToManagingUnit(
        this SeedPracticeGroup group, IReadOnlyDictionary<string, SeedPerson> peopleById)
    {
        var manager = peopleById[group.ManagerPersonId].ToPerson();
        var workers = group.MemberPersonIds
            .Where(id => id != group.ManagerPersonId)
            .Select(id => peopleById[id].ToPerson())
            .ToList();

        return new ManagingUnit
        {
            Id = group.Id,
            Name = group.Name,
            Manager = manager,
            CostCenterCode = group.CostCenterCode,
            Workers = workers
        };
    }
}
