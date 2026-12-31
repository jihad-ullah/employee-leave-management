using EmployeeLeave.Api.DTOs;

namespace EmployeeLeave.Api.Services;

public interface IDepartmentService
{
    Task<PagedResultDto<DepartmentDto>> GetAllAsync(DepartmentQueryDto query);
    Task<DepartmentDto> GetByIdAsync(int id);
    Task<DepartmentDto> CreateAsync(CreateDepartmentDto dto, int actorUserId);
    Task<DepartmentDto> UpdateAsync(int id, UpdateDepartmentDto dto, int actorUserId);
    Task DeleteAsync(int id, int actorUserId);
}