using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using MockWorkdayApi.Models;
using Shared.SeedData;
using Shared.SeedData.Models;

namespace MockWorkdayApi.Tests.Endpoints;

public class ManagingUnitEndpointTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;
    // No FIRM_TYPE is set in the test host, so the API defaults to the Legal firm.
    private readonly SeedDataSet _data = SeedDataProvider.Get(FirmType.Legal);

    public ManagingUnitEndpointTests(WebApplicationFactory<Program> factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task GetAllManagingUnits_ReturnsOkWithUnitsList()
    {
        var response = await _client.GetAsync("/api/managing-units");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var units = await response.Content.ReadFromJsonAsync<List<ManagingUnit>>();
        Assert.NotNull(units);
        Assert.Equal(_data.PracticeGroups.Count, units.Count);
    }

    [Fact]
    public async Task GetManagingUnitById_ValidId_ReturnsOkWithUnit()
    {
        var expected = _data.PracticeGroups[0];

        var response = await _client.GetAsync($"/api/managing-units/{expected.Id}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var unit = await response.Content.ReadFromJsonAsync<ManagingUnit>();
        Assert.NotNull(unit);
        Assert.Equal(expected.Id, unit.Id);
        Assert.Equal(expected.Name, unit.Name);
    }

    [Fact]
    public async Task GetManagingUnitById_InvalidId_ReturnsNotFound()
    {
        var response = await _client.GetAsync("/api/managing-units/does-not-exist");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task GetPersonsByManagingUnit_ValidId_ReturnsOkWithPersons()
    {
        var groupId = _data.PracticeGroups[0].Id;

        var response = await _client.GetAsync($"/api/managing-units/{groupId}/persons");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var persons = await response.Content.ReadFromJsonAsync<List<Person>>();
        Assert.NotNull(persons);
        Assert.NotEmpty(persons);
    }

    [Fact]
    public async Task GetPersonsByManagingUnit_InvalidId_ReturnsNotFound()
    {
        var response = await _client.GetAsync("/api/managing-units/does-not-exist/persons");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task GetAllManagingUnits_EachUnitHasManagerAndWorkers()
    {
        var response = await _client.GetAsync("/api/managing-units");
        var units = await response.Content.ReadFromJsonAsync<List<ManagingUnit>>();

        Assert.NotNull(units);
        foreach (var unit in units)
        {
            Assert.NotNull(unit.Manager);
            Assert.False(string.IsNullOrEmpty(unit.Manager.Id));
            Assert.NotNull(unit.Workers);
        }
    }
}
