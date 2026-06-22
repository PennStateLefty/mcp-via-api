using MockFinancialsApi.Services;

namespace MockFinancialsApi.Endpoints;

public static class TimesheetEndpoints
{
    public static RouteGroupBuilder MapTimesheetEndpoints(this IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup("/api/timesheets").WithTags("Timesheets");

        group.MapGet("/", (IFinancialsService svc) => TypedResults.Ok(svc.GetTimeEntries()))
            .WithName("GetAllTimesheets")
            .WithSummary("Get all timesheet entries")
            .WithDescription("Returns all billable time entries. Each entry references a person and a matter, with hours, bill rate, and computed amount.");

        group.MapGet("/by-person/{personId}", (string personId, IFinancialsService svc) =>
            TypedResults.Ok(svc.GetTimeEntriesByPerson(personId)))
            .WithName("GetTimesheetsByPerson")
            .WithSummary("Get timesheets for a person")
            .WithDescription("Returns all time entries logged by the specified person (matches a Workday person ID).");

        return group;
    }
}
