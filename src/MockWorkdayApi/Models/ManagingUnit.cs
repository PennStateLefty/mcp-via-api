namespace MockWorkdayApi.Models;

public class ManagingUnit
{
    public required string Id { get; set; }
    public required string Name { get; set; }
    public required Person Manager { get; set; }
    public required string CostCenterCode { get; set; }
    public required List<Person> Workers { get; set; }
}
