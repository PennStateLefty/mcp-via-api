using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using MockWorkdayApi.Models;
using Shared.SeedData;
using Shared.SeedData.Models;

namespace MockWorkdayApi.Tests.Endpoints;

public class PersonEndpointTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;
    // No FIRM_TYPE is set in the test host, so the API defaults to the Legal firm.
    private readonly SeedDataSet _data = SeedDataProvider.Get(FirmType.Legal);

    public PersonEndpointTests(WebApplicationFactory<Program> factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task GetAllPersons_ReturnsOkWithSeededPersons()
    {
        var response = await _client.GetAsync("/api/persons");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var persons = await response.Content.ReadFromJsonAsync<List<Person>>();
        Assert.NotNull(persons);
        Assert.Equal(_data.People.Count, persons.Count);
    }

    [Fact]
    public async Task GetPersonById_ValidId_ReturnsOkWithPerson()
    {
        var expected = _data.People[0];

        var response = await _client.GetAsync($"/api/persons/{expected.Id}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var person = await response.Content.ReadFromJsonAsync<Person>();
        Assert.NotNull(person);
        Assert.Equal(expected.Id, person.Id);
        Assert.Equal(expected.FirstName, person.FirstName);
        Assert.False(string.IsNullOrEmpty(person.PracticeGroupId));
        Assert.True(person.HourlyBillRate > 0);
    }

    [Fact]
    public async Task GetPersonById_InvalidId_ReturnsNotFound()
    {
        var response = await _client.GetAsync("/api/persons/does-not-exist");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
