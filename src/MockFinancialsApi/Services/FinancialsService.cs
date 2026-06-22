using Shared.SeedData.Models;

namespace MockFinancialsApi.Services;

public sealed class FinancialsService : IFinancialsService
{
    private readonly SeedDataSet _data;

    public FinancialsService(SeedDataSet data) => _data = data;

    public IReadOnlyList<SeedClient> GetClients() => _data.Clients;

    public SeedClient? GetClient(string id) =>
        _data.Clients.FirstOrDefault(c => c.Id == id);

    public IReadOnlyList<SeedMatter> GetMatters() => _data.Matters;

    public SeedMatter? GetMatter(string id) =>
        _data.Matters.FirstOrDefault(m => m.Id == id);

    public IReadOnlyList<SeedMatter> GetMattersByClient(string clientId) =>
        _data.Matters.Where(m => m.ClientId == clientId).ToList();

    public IReadOnlyList<SeedTimeEntry> GetTimeEntries() => _data.TimeEntries;

    public IReadOnlyList<SeedTimeEntry> GetTimeEntriesByMatter(string matterId) =>
        _data.TimeEntries.Where(t => t.MatterId == matterId).ToList();

    public IReadOnlyList<SeedTimeEntry> GetTimeEntriesByPerson(string personId) =>
        _data.TimeEntries.Where(t => t.PersonId == personId).ToList();

    public IReadOnlyList<SeedInvoice> GetInvoices() => _data.Invoices;

    public SeedInvoice? GetInvoice(string id) =>
        _data.Invoices.FirstOrDefault(i => i.Id == id);

    public IReadOnlyList<SeedInvoice> GetInvoicesByClient(string clientId) =>
        _data.Invoices.Where(i => i.ClientId == clientId).ToList();

    public IReadOnlyList<SeedInvoice> GetInvoicesByMatter(string matterId) =>
        _data.Invoices.Where(i => i.MatterId == matterId).ToList();
}
