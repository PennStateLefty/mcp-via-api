using System.ComponentModel;
using ModelContextProtocol.Server;
using MockWorkdayApi.Models;
using MockWorkdayApi.Services;

namespace MockWorkdayApi.McpTools;

[McpServerToolType]
public sealed class ManagingUnitTools
{
    [McpServerTool(Name = "getAllManagingUnits"), Description("Get all managing units (departments) in the organization. Returns department details including manager and workers.")]
    public static List<ManagingUnit> GetAllManagingUnits(IManagingUnitService managingUnitService)
    {
        return managingUnitService.GetAll();
    }

    [McpServerTool(Name = "getManagingUnitById"), Description("Get a managing unit by its unique ID. Returns the department with its manager, cost center code, and workers.")]
    public static ManagingUnit? GetManagingUnitById(IManagingUnitService managingUnitService, [Description("The unique identifier of the managing unit")] string id)
    {
        return managingUnitService.GetById(id);
    }

    [McpServerTool(Name = "getPersonsByManagingUnit"), Description("Get all persons (workers) assigned to a specific managing unit. Returns the list of workers in the department.")]
    public static List<Person> GetPersonsByManagingUnit(IPersonService personService, [Description("The unique identifier of the managing unit")] string managingUnitId)
    {
        return personService.GetByManagingUnit(managingUnitId);
    }
}
