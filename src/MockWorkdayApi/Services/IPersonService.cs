using MockWorkdayApi.Models;

namespace MockWorkdayApi.Services;

public interface IPersonService
{
    Person? GetById(string id);
    List<Person> GetAll();
    List<Person> GetByManagingUnit(string managingUnitId);
}
