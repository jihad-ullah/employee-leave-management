using EmployeeLeave.Api.DTOs;
using EmployeeLeave.Api.Entities;

namespace EmployeeLeave.Api.Repositories;

public interface IDepartmentRepository
{
    Task<(List<Department> Items, int TotalCount)> GetPagedAsync(DepartmentQueryDto query);
    Task<Department?> GetByIdAsync(int id);
    Task<bool> NameExistsAsync(string name, int? excludeId = null);
    Task<bool> HasUsersAsync(int departmentId);
    Task AddAsync(Department department);
    void Delete(Department department);
    Task AddActivityLogAsync(ActivityLog log);
    Task SaveChangesAsync();
}