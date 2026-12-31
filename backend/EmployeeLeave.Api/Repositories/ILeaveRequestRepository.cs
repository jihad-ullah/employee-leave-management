using EmployeeLeave.Api.DTOs;
using EmployeeLeave.Api.Entities;

namespace EmployeeLeave.Api.Repositories;

public interface ILeaveRequestRepository
{
    Task<(List<LeaveRequest> Items, int TotalCount)> GetPagedAsync(
        LeaveRequestQueryDto query,
        int? employeeIdFilter = null,
        int? managerIdFilter = null,
        int? managerDepartmentId = null);

    Task<LeaveRequest?> GetByIdWithDetailsAsync(int id);
    Task<User?> GetUserByIdAsync(int userId);
    Task<LeaveType?> GetActiveLeaveTypeAsync(int leaveTypeId);
    Task<List<Holiday>> GetHolidaysForYearAsync(int year);
    Task<bool> HasOverlappingLeaveAsync(int employeeId, DateOnly startDate, DateOnly endDate);
    Task<LeaveBalance?> GetLeaveBalanceAsync(int userId, int leaveTypeId, int year);
    Task<List<LeaveBalance>> GetUserBalancesAsync(int userId, int year);
    Task<Dictionary<int, decimal>> GetPendingDaysByLeaveTypeAsync(int userId, int year);

    Task AddAsync(LeaveRequest request);
    Task AddActivityLogAsync(ActivityLog log);
    Task SaveChangesAsync();

    Task<SpDecisionResultDto> ProcessDecisionViaStoredProcAsync(
        int leaveRequestId,
        int approverId,
        string decision,
        string? comment);

    Task CancelLeaveWithTransactionAsync(LeaveRequest request, int actorUserId);
}