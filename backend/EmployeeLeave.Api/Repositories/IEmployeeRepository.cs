using EmployeeLeave.Api.DTOs;
using EmployeeLeave.Api.Entities;

namespace EmployeeLeave.Api.Repositories;

public interface IEmployeeRepository
{
    Task<(List<User> Items, int TotalCount)> GetPagedAsync(EmployeeQueryDto query);
    Task<User?> GetByIdWithDetailsAsync(int id);
    Task<List<User>> GetManagersAsync();
    Task<bool> EmailExistsAsync(string email, int? excludeId = null);
    Task<bool> DepartmentExistsAsync(int departmentId);
    Task<bool> ManagerExistsAsync(int managerId);
    Task<List<LeaveType>> GetActiveLeaveTypesAsync();
    Task<bool> HasDependenciesAsync(int userId);
    Task RemoveUnusedBalancesAsync(int userId);
    Task AddAsync(User user);
    Task AddLeaveBalancesAsync(IEnumerable<LeaveBalance> balances);
    void Delete(User user);
    Task AddActivityLogAsync(ActivityLog log);
    Task SaveChangesAsync();
}