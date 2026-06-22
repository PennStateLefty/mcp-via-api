using MockFinancialsApi.Services;

namespace MockFinancialsApi.Endpoints;

public static class InvoiceEndpoints
{
    public static RouteGroupBuilder MapInvoiceEndpoints(this IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup("/api/invoices").WithTags("Invoices");

        group.MapGet("/", (IFinancialsService svc) => TypedResults.Ok(svc.GetInvoices()))
            .WithName("GetAllInvoices")
            .WithSummary("Get all invoices")
            .WithDescription("Returns all customer invoices. Each invoice aggregates time entries into per-person lines with a reconciled total.");

        group.MapGet("/{id}", (string id, IFinancialsService svc) =>
        {
            var invoice = svc.GetInvoice(id);
            return invoice is not null ? Results.Ok(invoice) : Results.NotFound();
        })
            .WithName("GetInvoiceById")
            .WithSummary("Get an invoice by ID")
            .WithDescription("Returns a single invoice by its unique identifier, including line items and total.");

        return group;
    }
}
