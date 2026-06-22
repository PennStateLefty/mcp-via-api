using MockWorkdayApi.Services;

namespace MockWorkdayApi.Endpoints;

public static class PersonEndpoints
{
    public static RouteGroupBuilder MapPersonEndpoints(this IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup("/api/persons")
            .WithTags("Persons");

        group.MapGet("/", (IPersonService personService) =>
        {
            return TypedResults.Ok(personService.GetAll());
        })
        .WithName("GetAllPersons")
        .WithSummary("Get all persons")
        .WithDescription("Returns a list of all persons in the system.");

        group.MapGet("/{id}", (string id, IPersonService personService) =>
        {
            var person = personService.GetById(id);
            return person is not null
                ? Results.Ok(person)
                : Results.NotFound();
        })
        .WithName("GetPersonById")
        .WithSummary("Get a person by ID")
        .WithDescription("Returns a single person by their unique identifier.");

        return group;
    }
}
