using MockWorkdayApi.Services;
using Shared.SeedData;
using Shared.SeedData.Models;

namespace MockWorkdayApi.Tests.Services;

public class PersonServiceTests
{
    private readonly SeedDataSet _data = SeedDataProvider.Get(FirmType.Legal);
    private readonly PersonService _personService;

    public PersonServiceTests()
    {
        _personService = new PersonService(_data);
    }

    [Fact]
    public void GetAll_ReturnsAllSeededPersons()
    {
        var persons = _personService.GetAll();
        Assert.Equal(_data.People.Count, persons.Count);
    }

    [Fact]
    public void GetById_ValidId_ReturnsPerson()
    {
        var expected = _data.People[0];
        var person = _personService.GetById(expected.Id);

        Assert.NotNull(person);
        Assert.Equal(expected.Id, person.Id);
        Assert.Equal(expected.FirstName, person.FirstName);
        Assert.Equal(expected.LastName, person.LastName);
    }

    [Fact]
    public void GetById_InvalidId_ReturnsNull()
    {
        Assert.Null(_personService.GetById("does-not-exist"));
    }

    [Fact]
    public void GetById_EmptyId_ReturnsNull()
    {
        Assert.Null(_personService.GetById(""));
    }

    [Fact]
    public void GetAll_AllPersonsHaveRequiredFields()
    {
        foreach (var person in _personService.GetAll())
        {
            Assert.False(string.IsNullOrEmpty(person.Id));
            Assert.False(string.IsNullOrEmpty(person.FirstName));
            Assert.False(string.IsNullOrEmpty(person.LastName));
            Assert.False(string.IsNullOrEmpty(person.Email));
            Assert.False(string.IsNullOrEmpty(person.JobTitle));
            Assert.False(string.IsNullOrEmpty(person.Phone));
            Assert.False(string.IsNullOrEmpty(person.PracticeGroupId));
            Assert.True(person.Salary > 0);
            Assert.True(person.HourlyBillRate > 0);
        }
    }

    [Fact]
    public void GetAll_PersonIdsAreUnique()
    {
        var ids = _personService.GetAll().Select(p => p.Id).ToList();
        Assert.Equal(ids.Count, ids.Distinct().Count());
    }

    [Fact]
    public void GetByManagingUnit_ValidUnitId_ReturnsWorkers()
    {
        var groupId = _data.PracticeGroups[0].Id;
        var workers = _personService.GetByManagingUnit(groupId);

        Assert.NotEmpty(workers);
        Assert.All(workers, w => Assert.Equal(groupId, w.PracticeGroupId));
        // Workers exclude the group manager (the only member with no manager).
        Assert.All(workers, w => Assert.NotNull(w.ManagerId));
    }

    [Fact]
    public void GetByManagingUnit_InvalidUnitId_ReturnsEmptyList()
    {
        Assert.Empty(_personService.GetByManagingUnit("does-not-exist"));
    }
}
