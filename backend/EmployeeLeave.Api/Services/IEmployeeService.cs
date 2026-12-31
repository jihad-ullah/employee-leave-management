using EmployeeLeave.Api.DTOs;

namespace EmployeeLeave.Api.Services;

public interface IEmployeeService
{
    Task<PagedResultDto<EmployeeDto>> GetAllAsync(EmployeeQueryDto query);
    Task<EmployeeDto> GetByIdAsync(int id);
    Task<List<ManagerOptionDto>> GetManagersAsync();
    Task<EmployeeDto> CreateAsync(CreateEmployeeDto dto, int actorUserId);
    Task<EmployeeDto> UpdateAsync(int id, UpdateEmployeeDto dto, int actorUserId);
    Task DeleteAsync(int id, int actorUserId);
}