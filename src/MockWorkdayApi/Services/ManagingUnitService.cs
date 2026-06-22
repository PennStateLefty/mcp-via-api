using MockWorkdayApi.Mapping;
using MockWorkdayApi.Models;
using Shared.SeedData.Models;

namespace MockWorkdayApi.Services;

public class ManagingUnitService : IManagingUnitService
{
    private readonly List<ManagingUnit> _managingUnits;

    public ManagingUnitService(SeedDataSet data)
    {
        var peopleById = data.People.ToDictionary(p => p.Id);
        _managingUnits = data.PracticeGroups
            .Select(g => g.ToManagingUnit(peopleById))
            .ToList();
    }

    public ManagingUnit? GetById(string id) =>
        _managingUnits.FirstOrDefault(mu => mu.Id == id);

    public List<ManagingUnit> GetAll() => _managingUnits;
}
