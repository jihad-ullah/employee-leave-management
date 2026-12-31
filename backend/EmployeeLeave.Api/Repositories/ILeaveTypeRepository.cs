using EmployeeLeave.Api.DTOs;
using EmployeeLeave.Api.Entities;

namespace EmployeeLeave.Api.Repositories;

public interface ILeaveTypeRepository
{
    Task<(List<LeaveType> Items, int TotalCount)> GetPagedAsync(LeaveTypeQueryDto query);
    Task<LeaveType?> GetByIdAsync(int id);
    Task<bool> NameExistsAsync(string name, int? excludeId = null);
    Task<List<int>> GetActiveUserIdsAsync();
    Task AddLeaveBalancesAsync(IEnumerable<LeaveBalance> balances);
    Task<bool> IsInUseAsync(int leaveTypeId);
    Task RemoveUnusedBalancesAsync(int leaveTypeId);
    Task AddAsync(LeaveType leaveType);
    void Delete(LeaveType leaveType);
    Task AddActivityLogAsync(ActivityLog log);
    Task SaveChangesAsync();
}