using System.ComponentModel;
using ModelContextProtocol.Server;
using MockWorkdayApi.Models;
using MockWorkdayApi.Services;

namespace MockWorkdayApi.McpTools;

[McpServerToolType]
public sealed class PersonTools
{
    [McpServerTool(Name = "getPersonById"), Description("Get a person by their unique ID. Returns person details including name, email, job title, salary, and phone number.")]
    public static Person? GetPersonById(IPersonService personService, [Description("The unique identifier of the person")] string id)
    {
        return personService.GetById(id);
    }

    [McpServerTool(Name = "getAllPersons"), Description("Get all persons in the system. Returns a complete list of all employees with their details.")]
    public static List<Person> GetAllPersons(IPersonService personService)
    {
        return personService.GetAll();
    }
}
