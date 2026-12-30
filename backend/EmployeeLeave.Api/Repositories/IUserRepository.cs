using EmployeeLeave.Api.Entities;

namespace EmployeeLeave.Api.Repositories;

public interface IUserRepository
{
    Task<User?> GetByEmailAsync(string email);
    Task<User?> GetByIdWithDetailsAsync(int id);
    Task<bool> EmailExistsAsync(string email);
    Task<bool> DepartmentExistsAsync(int departmentId);
    Task<List<LeaveType>> GetActiveLeaveTypesAsync();
    Task AddAsync(User user);
    Task AddLeaveBalancesAsync(IEnumerable<LeaveBalance> balances);
    Task AddActivityLogAsync(ActivityLog log);
    Task SaveChangesAsync();
}