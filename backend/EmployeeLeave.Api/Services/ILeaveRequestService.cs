using EmployeeLeave.Api.DTOs;

namespace EmployeeLeave.Api.Services;

public interface ILeaveRequestService
{
    Task<LeavePreviewDto> PreviewAsync(int employeeId, int leaveTypeId, DateOnly startDate, DateOnly endDate);
    Task<LeaveRequestDto> CreateAsync(int employeeId, CreateLeaveRequestDto dto);
    Task<PagedResultDto<LeaveRequestDto>> GetMyRequestsAsync(int employeeId, LeaveRequestQueryDto query);
    Task<PagedResultDto<LeaveRequestDto>> GetTeamOrAllRequestsAsync(int currentUserId, string currentRole, LeaveRequestQueryDto query);
    Task<LeaveRequestDto> GetByIdAsync(int id, int currentUserId, string currentRole);
    Task<LeaveRequestDto> ProcessDecisionAsync(int id, int approverId, string approverRole, LeaveDecisionDto dto);
    Task<LeaveRequestDto> CancelAsync(int id, int currentUserId, string currentRole);
    Task<List<LeaveBalanceDto>> GetBalancesAsync(int targetUserId, int year, int currentUserId, string currentRole);
}