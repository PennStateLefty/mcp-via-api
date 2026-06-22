using Moq;
using MockWorkdayApi.McpTools;
using MockWorkdayApi.Models;
using MockWorkdayApi.Services;

namespace MockWorkdayApi.Tests.McpTools;

public class ManagingUnitToolsTests
{
    private readonly Mock<IManagingUnitService> _mockManagingUnitService = new();
    private readonly Mock<IPersonService> _mockPersonService = new();

    private static Person SampleManager() => new()
    {
        Id = "P001",
        FirstName = "Avery",
        LastName = "Stone",
        Email = "avery.stone@test.com",
        JobTitle = "Partner",
        Phone = "555-0100",
        Salary = 250000m,
        HourlyBillRate = 750m,
        PracticeGroupId = "G01"
    };

    private static ManagingUnit SampleUnit() => new()
    {
        Id = "G01",
        Name = "Litigation",
        Manager = SampleManager(),
        CostCenterCode = "CC-001",
        Workers = []
    };

    [Fact]
    public void GetAllManagingUnits_ReturnsAllUnits()
    {
        _mockManagingUnitService.Setup(s => s.GetAll()).Returns([SampleUnit()]);

        var result = ManagingUnitTools.GetAllManagingUnits(_mockManagingUnitService.Object);

        Assert.Single(result);
        Assert.Equal("Litigation", result[0].Name);
    }

    [Fact]
    public void GetManagingUnitById_ReturnsUnitWhenFound()
    {
        _mockManagingUnitService.Setup(s => s.GetById("G01")).Returns(SampleUnit());

        var result = ManagingUnitTools.GetManagingUnitById(_mockManagingUnitService.Object, "G01");

        Assert.NotNull(result);
        Assert.Equal("Litigation", result.Name);
    }

    [Fact]
    public void GetManagingUnitById_ReturnsNullWhenNotFound()
    {
        _mockManagingUnitService.Setup(s => s.GetById("999")).Returns((ManagingUnit?)null);

        var result = ManagingUnitTools.GetManagingUnitById(_mockManagingUnitService.Object, "999");

        Assert.Null(result);
    }

    [Fact]
    public void GetPersonsByManagingUnit_ReturnsWorkersForValidUnit()
    {
        var workers = new List<Person>
        {
            new()
            {
                Id = "P002",
                FirstName = "Jordan",
                LastName = "Reed",
                Email = "jordan.reed@test.com",
                JobTitle = "Associate",
                Phone = "555-0101",
                Salary = 120000m,
                HourlyBillRate = 350m,
                PracticeGroupId = "G01",
                ManagerId = "P001"
            }
        };
        _mockPersonService.Setup(s => s.GetByManagingUnit("G01")).Returns(workers);

        var result = ManagingUnitTools.GetPersonsByManagingUnit(_mockPersonService.Object, "G01");

        Assert.Single(result);
        Assert.Equal("Jordan", result[0].FirstName);
    }

    [Fact]
    public void GetPersonsByManagingUnit_ReturnsEmptyListForInvalidUnit()
    {
        _mockPersonService.Setup(s => s.GetByManagingUnit("999")).Returns([]);

        var result = ManagingUnitTools.GetPersonsByManagingUnit(_mockPersonService.Object, "999");

        Assert.Empty(result);
    }
}
