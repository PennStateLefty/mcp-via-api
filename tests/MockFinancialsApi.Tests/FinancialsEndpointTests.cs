using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Mvc.Testing;
using Shared.SeedData;
using Shared.SeedData.Models;

namespace MockFinancialsApi.Tests;

public class FinancialsEndpointTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;
    // No FIRM_TYPE is set in the test host, so the API defaults to the Legal firm.
    private readonly SeedDataSet _data = SeedDataProvider.Get(FirmType.Legal);

    // The API serializes enums as strings, so match that when deserializing responses.
    private static readonly JsonSerializerOptions JsonOptions =
        new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

    public FinancialsEndpointTests(WebApplicationFactory<Program> factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task GetClients_ReturnsOkWithAllClients()
    {
        var response = await _client.GetAsync("/api/clients");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var clients = await response.Content.ReadFromJsonAsync<List<SeedClient>>(JsonOptions);
        Assert.NotNull(clients);
        Assert.Equal(_data.Clients.Count, clients.Count);
    }

    [Fact]
    public async Task GetClientById_ValidId_ReturnsOk()
    {
        var expected = _data.Clients[0];

        var response = await _client.GetAsync($"/api/clients/{expected.Id}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var client = await response.Content.ReadFromJsonAsync<SeedClient>(JsonOptions);
        Assert.NotNull(client);
        Assert.Equal(expected.Id, client.Id);
    }

    [Fact]
    public async Task GetClientById_InvalidId_ReturnsNotFound()
    {
        var response = await _client.GetAsync("/api/clients/does-not-exist");
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task GetMatters_ReturnsOkWithAllMatters()
    {
        var response = await _client.GetAsync("/api/matters");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var matters = await response.Content.ReadFromJsonAsync<List<SeedMatter>>(JsonOptions);
        Assert.NotNull(matters);
        Assert.Equal(_data.Matters.Count, matters.Count);
    }

    [Fact]
    public async Task GetTimesheets_ReturnsOkWithAllEntries()
    {
        var response = await _client.GetAsync("/api/timesheets");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var entries = await response.Content.ReadFromJsonAsync<List<SeedTimeEntry>>(JsonOptions);
        Assert.NotNull(entries);
        Assert.Equal(_data.TimeEntries.Count, entries.Count);
    }

    [Fact]
    public async Task GetInvoices_ReturnsOkWithAllInvoices()
    {
        var response = await _client.GetAsync("/api/invoices");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var invoices = await response.Content.ReadFromJsonAsync<List<SeedInvoice>>(JsonOptions);
        Assert.NotNull(invoices);
        Assert.Equal(_data.Invoices.Count, invoices.Count);
    }

    [Fact]
    public async Task Health_ReturnsOk()
    {
        var response = await _client.GetAsync("/healthz");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}
