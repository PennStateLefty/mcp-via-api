using MockFinancialsApi.Services;
using Shared.SeedData;
using Shared.SeedData.Models;

namespace MockFinancialsApi.Tests;

public class FinancialsServiceTests
{
    private readonly SeedDataSet _data = SeedDataProvider.Get(FirmType.Legal);
    private readonly FinancialsService _service;

    public FinancialsServiceTests()
    {
        _service = new FinancialsService(_data);
    }

    [Fact]
    public void GetClients_ReturnsAllClients()
    {
        Assert.Equal(_data.Clients.Count, _service.GetClients().Count);
    }

    [Fact]
    public void GetClient_ValidId_ReturnsClient()
    {
        var expected = _data.Clients[0];
        var client = _service.GetClient(expected.Id);

        Assert.NotNull(client);
        Assert.Equal(expected.Id, client.Id);
    }

    [Fact]
    public void GetClient_InvalidId_ReturnsNull()
    {
        Assert.Null(_service.GetClient("does-not-exist"));
    }

    [Fact]
    public void GetMattersByClient_ReturnsOnlyThatClientsMatters()
    {
        var clientId = _data.Matters[0].ClientId;
        var matters = _service.GetMattersByClient(clientId);

        Assert.NotEmpty(matters);
        Assert.All(matters, m => Assert.Equal(clientId, m.ClientId));
    }

    [Fact]
    public void GetTimeEntriesByMatter_ReturnsOnlyThatMattersEntries()
    {
        var matterId = _data.TimeEntries[0].MatterId;
        var entries = _service.GetTimeEntriesByMatter(matterId);

        Assert.NotEmpty(entries);
        Assert.All(entries, t => Assert.Equal(matterId, t.MatterId));
    }

    [Fact]
    public void GetTimeEntriesByPerson_ReturnsOnlyThatPersonsEntries()
    {
        var personId = _data.TimeEntries[0].PersonId;
        var entries = _service.GetTimeEntriesByPerson(personId);

        Assert.NotEmpty(entries);
        Assert.All(entries, t => Assert.Equal(personId, t.PersonId));
    }

    [Fact]
    public void GetInvoicesByClient_ReturnsOnlyThatClientsInvoices()
    {
        var clientId = _data.Invoices[0].ClientId;
        var invoices = _service.GetInvoicesByClient(clientId);

        Assert.NotEmpty(invoices);
        Assert.All(invoices, i => Assert.Equal(clientId, i.ClientId));
    }

    [Fact]
    public void GetInvoicesByMatter_ReturnsOnlyThatMattersInvoices()
    {
        var matterId = _data.Invoices[0].MatterId;
        var invoices = _service.GetInvoicesByMatter(matterId);

        Assert.NotEmpty(invoices);
        Assert.All(invoices, i => Assert.Equal(matterId, i.MatterId));
    }

    [Fact]
    public void GetInvoice_ValidId_ReturnsInvoice()
    {
        var expected = _data.Invoices[0];
        var invoice = _service.GetInvoice(expected.Id);

        Assert.NotNull(invoice);
        Assert.Equal(expected.Id, invoice.Id);
    }
}
