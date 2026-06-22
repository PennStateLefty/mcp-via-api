using Shared.SeedData.Models;

namespace MockFinancialsApi.Services;

/// <summary>
/// Read access to the firm's financial data (clients, matters/engagements,
/// timesheets, and invoices), all keyed off the same shared seed as the Workday service.
/// </summary>
public interface IFinancialsService
{
    IReadOnlyList<SeedClient> GetClients();
    SeedClient? GetClient(string id);

    IReadOnlyList<SeedMatter> GetMatters();
    SeedMatter? GetMatter(string id);
    IReadOnlyList<SeedMatter> GetMattersByClient(string clientId);

    IReadOnlyList<SeedTimeEntry> GetTimeEntries();
    IReadOnlyList<SeedTimeEntry> GetTimeEntriesByMatter(string matterId);
    IReadOnlyList<SeedTimeEntry> GetTimeEntriesByPerson(string personId);

    IReadOnlyList<SeedInvoice> GetInvoices();
    SeedInvoice? GetInvoice(string id);
    IReadOnlyList<SeedInvoice> GetInvoicesByClient(string clientId);
    IReadOnlyList<SeedInvoice> GetInvoicesByMatter(string matterId);
}
