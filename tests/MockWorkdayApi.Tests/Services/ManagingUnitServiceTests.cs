using MockWorkdayApi.Services;
using Shared.SeedData;
using Shared.SeedData.Models;

namespace MockWorkdayApi.Tests.Services;

public class ManagingUnitServiceTests
{
    private readonly SeedDataSet _data = SeedDataProvider.Get(FirmType.Legal);
    private readonly ManagingUnitService _service;

    public ManagingUnitServiceTests()
    {
        _service = new ManagingUnitService(_data);
    }

    [Fact]
    public void GetAll_ReturnsAllPracticeGroups()
    {
        var units = _service.GetAll();
        Assert.Equal(_data.PracticeGroups.Count, units.Count);
    }

    [Fact]
    public void GetById_ValidId_ReturnsCorrectUnit()
    {
        var expected = _data.PracticeGroups[0];
        var unit = _service.GetById(expected.Id);

        Assert.NotNull(unit);
        Assert.Equal(expected.Id, unit.Id);
        Assert.Equal(expected.Name, unit.Name);
    }

    [Fact]
    public void GetById_InvalidId_ReturnsNull()
    {
        Assert.Null(_service.GetById("does-not-exist"));
    }

    [Fact]
    public void GetAll_AllUnitsHaveManagers()
    {
        foreach (var unit in _service.GetAll())
        {
            Assert.NotNull(unit.Manager);
            Assert.False(string.IsNullOrEmpty(unit.Manager.Id));
            Assert.False(string.IsNullOrEmpty(unit.Manager.FirstName));
        }
    }

    [Fact]
    public void GetAll_AllUnitsHaveRequiredFields()
    {
        foreach (var unit in _service.GetAll())
        {
            Assert.False(string.IsNullOrEmpty(unit.Id));
            Assert.False(string.IsNullOrEmpty(unit.Name));
            Assert.False(string.IsNullOrEmpty(unit.CostCenterCode));
            Assert.NotNull(unit.Workers);
        }
    }

    [Fact]
    public void GetAll_AllUnitsHaveWorkers()
    {
        Assert.All(_service.GetAll(), unit => Assert.NotEmpty(unit.Workers));
    }

    [Fact]
    public void GetAll_UnitIdsAreUnique()
    {
        var ids = _service.GetAll().Select(u => u.Id).ToList();
        Assert.Equal(ids.Count, ids.Distinct().Count());
    }

    [Fact]
    public void GetAll_CostCenterCodesFollowConvention()
    {
        Assert.All(_service.GetAll(), unit => Assert.StartsWith("CC-", unit.CostCenterCode));
    }

    [Fact]
    public void GetAll_ManagerIsNotInWorkersList()
    {
        foreach (var unit in _service.GetAll())
        {
            Assert.DoesNotContain(unit.Workers, w => w.Id == unit.Manager.Id);
        }
    }
}
