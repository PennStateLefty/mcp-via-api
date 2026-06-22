using MockWorkdayApi.Services;

namespace MockWorkdayApi.Endpoints;

public static class ManagingUnitEndpoints
{
    public static RouteGroupBuilder MapManagingUnitEndpoints(this IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup("/api/managing-units")
            .WithTags("Managing Units");

        group.MapGet("/", (IManagingUnitService managingUnitService) =>
        {
            return TypedResults.Ok(managingUnitService.GetAll());
        })
        .WithName("GetAllManagingUnits")
        .WithSummary("Get all managing units")
        .WithDescription("Returns a list of all managing units (departments) in the organization.");

        group.MapGet("/{id}", (string id, IManagingUnitService managingUnitService) =>
        {
            var unit = managingUnitService.GetById(id);
            return unit is not null
                ? Results.Ok(unit)
                : Results.NotFound();
        })
        .WithName("GetManagingUnitById")
        .WithSummary("Get a managing unit by ID")
        .WithDescription("Returns a single managing unit by its unique identifier.");

        group.MapGet("/{id}/persons", (string id, IManagingUnitService managingUnitService) =>
        {
            var unit = managingUnitService.GetById(id);
            if (unit is null) return Results.NotFound();
            return Results.Ok(unit.Workers);
        })
        .WithName("GetPersonsByManagingUnit")
        .WithSummary("Get persons in a managing unit")
        .WithDescription("Returns all persons (workers) assigned to a specific managing unit.");

        return group;
    }
}
