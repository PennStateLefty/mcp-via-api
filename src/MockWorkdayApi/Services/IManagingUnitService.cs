using MockWorkdayApi.Models;

namespace MockWorkdayApi.Services;

public interface IManagingUnitService
{
    ManagingUnit? GetById(string id);
    List<ManagingUnit> GetAll();
}
