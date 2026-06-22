using MockFinancialsApi.Services;

namespace MockFinancialsApi.Endpoints;

public static class MatterEndpoints
{
    public static RouteGroupBuilder MapMatterEndpoints(this IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup("/api/matters").WithTags("Matters");

        group.MapGet("/", (IFinancialsService svc) => TypedResults.Ok(svc.GetMatters()))
            .WithName("GetAllMatters")
            .WithSummary("Get all matters")
            .WithDescription("Returns all matters/engagements, each tied to a client, responsible partner, and practice group.");

        group.MapGet("/{id}", (string id, IFinancialsService svc) =>
        {
            var matter = svc.GetMatter(id);
            return matter is not null ? Results.Ok(matter) : Results.NotFound();
        })
            .WithName("GetMatterById")
            .WithSummary("Get a matter by ID")
            .WithDescription("Returns a single matter/engagement by its unique identifier.");

        group.MapGet("/{id}/timesheets", (string id, IFinancialsService svc) =>
        {
            if (svc.GetMatter(id) is null) return Results.NotFound();
            return Results.Ok(svc.GetTimeEntriesByMatter(id));
        })
            .WithName("GetTimesheetsByMatter")
            .WithSummary("Get timesheets for a matter")
            .WithDescription("Returns all time entries logged against the specified matter/engagement.");

        group.MapGet("/{id}/invoices", (string id, IFinancialsService svc) =>
        {
            if (svc.GetMatter(id) is null) return Results.NotFound();
            return Results.Ok(svc.GetInvoicesByMatter(id));
        })
            .WithName("GetInvoicesByMatter")
            .WithSummary("Get invoices for a matter")
            .WithDescription("Returns all invoices generated for the specified matter/engagement.");

        return group;
    }
}
