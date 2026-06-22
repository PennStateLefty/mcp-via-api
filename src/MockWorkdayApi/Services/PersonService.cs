using MockWorkdayApi.Mapping;
using MockWorkdayApi.Models;
using Shared.SeedData.Models;

namespace MockWorkdayApi.Services;

public class PersonService : IPersonService
{
    private readonly List<Person> _persons;

    public PersonService(SeedDataSet data)
    {
        _persons = data.People.Select(p => p.ToPerson()).ToList();
    }

    public Person? GetById(string id) =>
        _persons.FirstOrDefault(p => p.Id == id);

    public List<Person> GetAll() => _persons;

    /// <summary>Returns the workers in a managing unit (practice group), excluding its manager.</summary>
    public List<Person> GetByManagingUnit(string managingUnitId)
    {
        // Within a group, the manager is the sole member with no manager of their own;
        // everyone else is a worker.
        return _persons
            .Where(p => p.PracticeGroupId == managingUnitId && p.ManagerId is not null)
            .ToList();
    }
}
