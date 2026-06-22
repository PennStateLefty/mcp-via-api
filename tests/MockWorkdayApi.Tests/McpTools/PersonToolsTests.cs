using Moq;
using MockWorkdayApi.McpTools;
using MockWorkdayApi.Models;
using MockWorkdayApi.Services;

namespace MockWorkdayApi.Tests.McpTools;

public class PersonToolsTests
{
    private readonly Mock<IPersonService> _mockPersonService = new();

    private static Person SamplePerson(string id = "P001") => new()
    {
        Id = id,
        FirstName = "Avery",
        LastName = "Stone",
        Email = "avery.stone@test.com",
        JobTitle = "Partner",
        Phone = "555-0100",
        Salary = 250000m,
        HourlyBillRate = 750m,
        PracticeGroupId = "G01"
    };

    [Fact]
    public void GetAllPersons_ReturnsAllPersons()
    {
        var expected = new List<Person> { SamplePerson("P001"), SamplePerson("P002") };
        _mockPersonService.Setup(s => s.GetAll()).Returns(expected);

        var result = PersonTools.GetAllPersons(_mockPersonService.Object);

        Assert.Equal(2, result.Count);
        Assert.Equal("P001", result[0].Id);
    }

    [Fact]
    public void GetPersonById_ReturnsPersonWhenFound()
    {
        _mockPersonService.Setup(s => s.GetById("P001")).Returns(SamplePerson("P001"));

        var result = PersonTools.GetPersonById(_mockPersonService.Object, "P001");

        Assert.NotNull(result);
        Assert.Equal("P001", result.Id);
    }

    [Fact]
    public void GetPersonById_ReturnsNullWhenNotFound()
    {
        _mockPersonService.Setup(s => s.GetById("999")).Returns((Person?)null);

        var result = PersonTools.GetPersonById(_mockPersonService.Object, "999");

        Assert.Null(result);
    }
}
