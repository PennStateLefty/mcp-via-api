using MockFinancialsApi.Services;

namespace MockFinancialsApi.Endpoints;

public static class ClientEndpoints
{
    public static RouteGroupBuilder MapClientEndpoints(this IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup("/api/clients").WithTags("Clients");

        group.MapGet("/", (IFinancialsService svc) => TypedResults.Ok(svc.GetClients()))
            .WithName("GetAllClients")
            .WithSummary("Get all clients")
            .WithDescription("Returns all clients (customers) of the firm, including industry and primary contact.");

        group.MapGet("/{id}", (string id, IFinancialsService svc) =>
        {
            var client = svc.GetClient(id);
            return client is not null ? Results.Ok(client) : Results.NotFound();
        })
            .WithName("GetClientById")
            .WithSummary("Get a client by ID")
            .WithDescription("Returns a single client by its unique identifier.");

        group.MapGet("/{id}/matters", (string id, IFinancialsService svc) =>
        {
            if (svc.GetClient(id) is null) return Results.NotFound();
            return Results.Ok(svc.GetMattersByClient(id));
        })
            .WithName("GetMattersByClient")
            .WithSummary("Get matters for a client")
            .WithDescription("Returns all matters/engagements performed for the specified client.");

        group.MapGet("/{id}/invoices", (string id, IFinancialsService svc) =>
        {
            if (svc.GetClient(id) is null) return Results.NotFound();
            return Results.Ok(svc.GetInvoicesByClient(id));
        })
            .WithName("GetInvoicesByClient")
            .WithSummary("Get invoices for a client")
            .WithDescription("Returns all invoices billed to the specified client.");

        return group;
    }
}
